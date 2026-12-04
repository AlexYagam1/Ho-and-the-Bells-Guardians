using System;
using System.Collections.Generic;
using System.Linq;
using HoAndTheBells.Party;
namespace HoAndTheBells.Combat
{
    // Defeat notifications run after every unique party member has received the area hit.
    public static class PartyDamageBatch
    {
        private static int depth;
        private static readonly Queue<Action> notifications=new Queue<Action>();
        public static void Notify(Action action){if(depth>0)notifications.Enqueue(action);else action();}
        public static void Apply(IEnumerable<PartyTarget> targets,AttackImpact impact)
        {
            depth++;
            try
            {
                foreach(var target in targets.Where(t=>t && t.IsAlive).GroupBy(t=>t.characterId).Select(g=>g.First()).ToArray())
                    target.ReceiveHit(impact);
            }
            finally{if(--depth==0)while(notifications.Count>0)notifications.Dequeue()();}
        }
    }
}
