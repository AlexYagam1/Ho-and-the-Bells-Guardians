using System.Collections;
using System.Collections.Generic;
using HoAndTheBells.Player;
using UnityEngine;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    public sealed class PlayerDamageHud : MonoBehaviour
    {
        [SerializeField] private CanvasGroup heartsGroup;
        [SerializeField] private HeartGraphic[] leftHalves, rightHalves;
        [SerializeField] private Image redFlash;
        [SerializeField, Min(.01f)] private float splitSeconds = .7f;
        [SerializeField, Min(0)] private float holdSeconds = 2f;
        [SerializeField, Min(.01f)] private float hideSeconds = .4f;
        [SerializeField, Min(.01f)] private float redSeconds = .35f;
        [SerializeField, Range(0, 1)] private float redOpacity = .65f;
        [SerializeField] private Color heartColor = new Color(.94f, .2f, .28f, 1);
        [SerializeField] private Color redColor = new Color(.85f, 0, .025f, 1);
        [SerializeField] private Vector2 splitTravel = new Vector2(26, 90);
        [SerializeField] private float splitLift = 10;
        [SerializeField] private float splitRotation = 45;
        private readonly Queue<CatDamage> pending = new Queue<CatDamage>();
        private Coroutine animationRoutine;
        private Vector2[] positions;
        private float redRemaining;
        public bool IsAnimating => animationRoutine != null || pending.Count > 0;
        public float Alpha => heartsGroup.alpha;

        private void Awake()
        {
            positions = new Vector2[leftHalves.Length];
            for (int i = 0; i < positions.Length; i++) positions[i] = leftHalves[i].rectTransform.anchoredPosition;
            Clear();
        }
        public void Present(CatDamage damage)
        {
            pending.Enqueue(damage);
            if (damage.Cause == DamageCause.Common) redRemaining = redSeconds;
            if (animationRoutine == null) animationRoutine = StartCoroutine(Animate());
        }
        private void Update()
        {
            redRemaining = Mathf.Max(0, redRemaining - Time.deltaTime);
            redFlash.color = new Color(redColor.r, redColor.g, redColor.b, redOpacity * Mathf.Clamp01(redRemaining / redSeconds));
        }
        private IEnumerator Animate()
        {
            while (true)
            {
                while (pending.Count > 0)
                {
                    var damage = pending.Dequeue();
                    ResetHearts(damage.Before);
                    float from = heartsGroup.alpha;
                    for (float t = 0; t < .15f; t += Time.deltaTime)
                    { heartsGroup.alpha = Mathf.Lerp(from, 1, t / .15f); yield return null; }
                    heartsGroup.alpha = 1;
                    int index = damage.Before - 1;
                    for (float t = 0; t < splitSeconds; t += Time.deltaTime)
                    {
                        float u = Mathf.Clamp01(t / splitSeconds);
                        AnimateHalf(leftHalves[index], positions[index], -1, u);
                        AnimateHalf(rightHalves[index], positions[index], 1, u);
                        yield return null;
                    }
                    ResetHearts(damage.After);
                }
                float deadline = Time.time + holdSeconds;
                while (Time.time < deadline && pending.Count == 0) yield return null;
                if (pending.Count > 0) continue;
                for (float t = 0; t < hideSeconds && pending.Count == 0; t += Time.deltaTime)
                { heartsGroup.alpha = 1 - Mathf.Clamp01(t / hideSeconds); yield return null; }
                if (pending.Count > 0) continue;
                heartsGroup.alpha = 0;
                break;
            }
            animationRoutine = null;
        }
        private void AnimateHalf(HeartGraphic half, Vector2 origin, float direction, float u)
        {
            half.rectTransform.anchoredPosition = origin + new Vector2(direction * splitTravel.x * u, splitLift * u - splitTravel.y * u * u);
            half.rectTransform.localRotation = Quaternion.Euler(0, 0, -direction * splitRotation * u);
            half.color = new Color(heartColor.r, heartColor.g, heartColor.b, 1 - u);
        }
        private void ResetHearts(int count)
        {
            for (int i = 0; i < positions.Length; i++)
                foreach (var half in new[] { leftHalves[i], rightHalves[i] })
                {
                    half.gameObject.SetActive(i < count);
                    half.rectTransform.anchoredPosition = positions[i];
                    half.rectTransform.localRotation = Quaternion.identity;
                    half.color = heartColor;
                }
        }
        public void Clear()
        {
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = null; pending.Clear(); redRemaining = 0;
            heartsGroup.alpha = 0; redFlash.color = Color.clear;
            if (positions != null) ResetHearts(0);
        }
        private void OnDisable() => Clear();
    }
}
