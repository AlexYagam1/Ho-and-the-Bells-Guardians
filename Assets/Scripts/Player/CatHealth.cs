using System;
using UnityEngine;

namespace HoAndTheBells.Player
{
    public enum DamageCause { Void, Common }

    public readonly struct CatDamage
    {
        public readonly int Before, After;
        public readonly DamageCause Cause;
        public CatDamage(int before, int after, DamageCause cause)
        { Before = before; After = after; Cause = cause; }
    }

    public sealed class CatHealth : MonoBehaviour
    {
        public const int MaximumLives = 7;
        [SerializeField] private bool invulnerable;
        private int current = MaximumLives;
        public int Current => current;
        public bool Invulnerable => invulnerable || RecoveryProtected;
        public bool RecoveryProtected { get; set; }
        public event Action<CatDamage> Damaged;
        public event Action<int> LivesChanged;
        public event Action Depleted;

        public bool TakeDamage(DamageCause cause = DamageCause.Common, int amount = 1)
        {
            if (Invulnerable || current <= 0) return false;
            if(amount<=0)return false;
            var damage = new CatDamage(current, Mathf.Max(0,current - amount), cause);
            current = damage.After;
            LivesChanged?.Invoke(current);
            HoAndTheBells.Combat.PartyDamageBatch.Notify(()=>{Damaged?.Invoke(damage);if(damage.After==0)Depleted?.Invoke();});
            return true;
        }
        public void RestoreAll()
        {
            RestoreLives(MaximumLives);
        }
        public void RestoreLives(int lives)
        {
            current = Mathf.Clamp(lives, 0, MaximumLives);
            LivesChanged?.Invoke(current);
        }
    }
}
