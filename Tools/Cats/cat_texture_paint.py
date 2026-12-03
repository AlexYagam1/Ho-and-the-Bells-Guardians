"""Surface-space cartoon paint, rasterized into the authored UVs (Blender NumPy)."""
import struct
import zlib
import numpy as np

SIZE = 2048
PALETTES = {
    '01_Ardosia': dict(coat='#465B79', shade='#293744', light='#4C6273', accent='#A4B5CE',
                       belly='#7F91AA', muzzle='#AFBBCB', scarf='#EF8C9C', dark='#243149', ear='#EB9CA8'),
    '02_Petroleo': dict(coat='#2E4166', shade='#1B2D37', light='#38565E', accent='#92A8CB',
                        belly='#6D80A2', muzzle='#9BAAC2', scarf='#F6C96A', dark='#1A2945', ear='#98CFC1'),
    '03_Laranja': dict(coat='#EF9A43', shade='#C66D32', light='#FFC16B', accent='#AB5431',
                       belly='#FFE0A1', muzzle='#FFF0CC', scarf='#4DA8BD', dark='#57382D', ear='#EB9A91'),
    '04_Branco': dict(coat='#F1EEDF', shade='#C4D5DD', light='#FFF9EA', accent='#64B9D2',
                      belly='#FFFAEB', muzzle='#FFFFFF', scarf='#E97C83', dark='#354C61', ear='#F2B2B1'),
    '05_Alien': dict(coat='#82D794', shade='#4FAE84', light='#B3EFA8', accent='#328C81',
                     belly='#D5F4B2', muzzle='#E3FFCC', scarf='#9A80D8', dark='#254E53', ear='#C0B2F1'),
}


def rgb(value):
    return np.array([int(value[i:i + 2], 16) / 255 for i in (1, 3, 5)], dtype=np.float32)


def png(path, pixels):
    height, width = pixels.shape[:2]
    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
    raw = b''.join(b'\0' + row.tobytes() for row in pixels)
    path.write_bytes(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 2, 0, 0, 0))
                     + chunk(b'IDAT', zlib.compress(raw, 6)) + chunk(b'IEND', b''))


def surface_samples(obj):
    """Interpolate undeformed rest positions, so paint follows skinning after baking."""
    mesh = obj.data
    mesh.calc_loop_triangles()
    uv = mesh.uv_layers.active.data
    points = np.array([tuple(obj.matrix_world @ v.co) for v in mesh.vertices], dtype=np.float32)
    position = np.zeros((SIZE, SIZE, 3), dtype=np.float32)
    occupied = np.zeros((SIZE, SIZE), dtype=bool)
    whiskers = np.zeros_like(occupied)
    overlap = np.zeros_like(occupied)
    whisker_indices = whisker_vertices(mesh, points)
    degenerate = 0
    for tri in mesh.loop_triangles:
        t = np.array([uv[i].uv[:] for i in tri.loops]) * SIZE
        a, b, c = t
        denom = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(denom) < 1e-7:
            degenerate += 1
            continue
        low = np.maximum(np.floor(t.min(axis=0)).astype(int), 0)
        high = np.minimum(np.ceil(t.max(axis=0)).astype(int), SIZE - 1)
        xx, yy = np.meshgrid(np.arange(low[0], high[0] + 1) + .5, np.arange(low[1], high[1] + 1) + .5)
        wa = ((b[1] - c[1]) * (xx - c[0]) + (c[0] - b[0]) * (yy - c[1])) / denom
        wb = ((c[1] - a[1]) * (xx - c[0]) + (a[0] - c[0]) * (yy - c[1])) / denom
        wc = 1 - wa - wb
        inside = (wa > 0) & (wb > 0) & (wc > 0)
        region = np.s_[low[1]:high[1] + 1, low[0]:high[0] + 1]
        overlap[region] |= occupied[region] & inside
        xyz = wa[..., None] * points[tri.vertices[0]] + wb[..., None] * points[tri.vertices[1]] + wc[..., None] * points[tri.vertices[2]]
        position[region][inside] = xyz[inside]
        if all(i in whisker_indices for i in tri.vertices):
            whiskers[region][inside] = True
        occupied[region] |= inside
    return position, occupied, {'degenerate_uv_triangles': degenerate, 'overlap_pixels': int(overlap.sum()),
                                'coverage': float(occupied.mean()),
                                'whisker_vertices': len(whisker_indices)}, whiskers


def whisker_vertices(mesh, points):
    """Identify the disconnected whisker parts, rather than painting the cheek or just the tips."""
    adjacent = [set() for _ in mesh.vertices]
    for edge in mesh.edges:
        a, b = edge.vertices
        adjacent[a].add(b)
        adjacent[b].add(a)
    seen, result = set(), set()
    for vertex in mesh.vertices:
        if vertex.index in seen: continue
        group, todo = [], [vertex.index]
        seen.add(vertex.index)
        while todo:
            index = todo.pop()
            group.append(index)
            for neighbor in adjacent[index] - seen:
                seen.add(neighbor)
                todo.append(neighbor)
        p = points[group]
        if len(group) == 20 and p[:, 2].min() > 3 and p[:, 2].max() < 4 and p[:, 1].max() < -.5:
            result.update(group)
    return result


def soft(distance, width=.012):
    return np.clip(.5 - distance / width, 0, 1).astype(np.float32)


def ellipse(x, z, cx, cz, rx, rz):
    return soft(((x - cx) / rx) ** 2 + ((z - cz) / rz) ** 2 - 1, .07)


def line(x, z, a, b, width):
    dx, dz = b[0] - a[0], b[1] - a[1]
    t = np.clip(((x - a[0]) * dx + (z - a[1]) * dz) / (dx * dx + dz * dz), 0, 1)
    return soft(np.sqrt((x - a[0] - t * dx) ** 2 + (z - a[1] - t * dz) ** 2) - width)


def cat_layers(points, variant, whiskers):
    x, y, z = points.T
    ax = abs(x)
    front = soft(y + .48, .10)
    layers = []
    belly = ellipse(x, z, 0, 1.65, .64 if variant != 'gordo' else .86, .9) * front
    layers.append((belly, 'belly', 1))
    # The stripes wrap in rest space; they stay continuous across every UV seam.
    tail = soft(1.30 - y, .1) * soft(z - 2.8, .1)
    rings = soft(abs(np.sin(y * 6.5 + z * 1.8)) - .37, .10)
    arm = soft(1.25 - ax, .08) * soft(z - 2.95) * soft(1.8 - z)
    layers.append((tail * rings, 'accent', .85))
    layers.append((arm * soft(abs(np.sin(ax * 8 + z * 2)) - .26, .09), 'arm_stripe', .85))
    muzzle = np.maximum(ellipse(x, z, -.23, 3.52, .36, .30), ellipse(x, z, .23, 3.52, .36, .30)) * front
    layers.append((muzzle, 'muzzle', .88))
    # Two tapered chevrons reproduce the closed, cheerful eyes in the reference.
    eye = np.maximum(line(ax, z, (.38, 3.99), (.78, 4.10), .035),
                     line(ax, z, (.38, 3.99), (.77, 3.96), .032)) * front
    halo = np.maximum(line(ax, z, (.38, 3.99), (.78, 4.10), .065),
                      line(ax, z, (.38, 3.99), (.77, 3.96), .060)) * front
    layers.extend([(halo, 'dark', 1), (eye, 'accent', 1)])
    nose = soft(abs(x) - (.115 * np.clip((z - 3.63) / .15, 0, 1)), .01) * soft(3.63 - z) * soft(z - 3.78) * front
    layers.append((nose, 'dark', 1))
    nose_center = ellipse(x, z, -.025, 3.735, .045, .018) * front
    layers.append((nose_center, 'ear', .9))
    mouth_z = 3.39 + 4.4 * (ax - .18) ** 2
    mouth = soft(abs(z - mouth_z) - .025) * soft(ax - .37) * soft(3.37 - z) * front
    mouth = np.maximum(mouth, line(x, z, (0, 3.65), (0, 3.53), .024) * front)
    layers.append((mouth, 'dark', 1))
    cheek = ellipse(ax, z, .78, 3.63, .14, .065) * front
    layers.append((cheek, 'ear', .55))
    layers.append((whiskers, 'accent', 1))
    return layers


def accessory_layers(points, obj):
    lo, hi = points.min(axis=0), points.max(axis=0)
    p = (points - lo) / np.maximum(hi - lo, .001)
    x, y, z = p.T
    if obj.name.startswith('Agulha') or obj.name == 'Circle':
        return [(np.ones_like(x), 'muzzle', 1), (soft(z - .18, .03), 'scarf', 1),
                (soft(x - .35, .03), 'belly', .4)]
    if obj.name.startswith('Al'):
        return [(np.ones_like(x), 'shade', 1), (soft(abs(z - .5) - .40, .025), 'scarf', .8)]
    flap = soft(.68 - z, .02)
    seam = soft(abs(z - .68) - .015, .01)
    border = soft(np.minimum(x, 1 - x) - .065, .02)
    buckle = ellipse(x, z, .5, .66, .09, .09)
    return [(np.ones_like(x), 'scarf', 1), (flap, 'light', .30), (seam, 'dark', .65),
            (border, 'dark', .35), (buckle, 'dark', 1),
            (ellipse(x, z, .5, .66, .052, .055), 'muzzle', 1)]


def paint(obj, position, occupied, palette, layers):
    colors = np.tile(rgb(palette['coat']), (int(occupied.sum()), 1))
    for mask, role, alpha in layers:
        if role == 'arm_stripe':
            if palette is PALETTES['01_Ardosia'] or palette is PALETTES['02_Petroleo']:
                continue
            role = 'accent'
        a = (mask * alpha)[:, None]
        colors = colors * (1 - a) + rgb(palette[role]) * a
    pixels = np.zeros((SIZE, SIZE, 3), dtype=np.float32)
    pixels[occupied] = colors
    filled = occupied.copy()
    # Twelve pixels of deterministic edge dilation protect mip filtering; no wrap at tile edges.
    for _ in range(12):
        grown = filled.copy()
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            source = np.roll(filled, (dy, dx), (0, 1))
            if dy: source[0 if dy > 0 else -1, :] = False
            if dx: source[:, 0 if dx > 0 else -1] = False
            take = source & ~grown
            pixels[take] = np.roll(pixels, (dy, dx), (0, 1))[take]
            grown |= take
        filled = grown
    pixels[~filled] = rgb(palette['coat'])
    return np.uint8(np.clip(pixels[::-1] * 255 + .5, 0, 255))
