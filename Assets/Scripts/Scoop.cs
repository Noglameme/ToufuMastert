using UnityEngine;

namespace Tofu
{
    /// <summary>木勺：能舀一勺，也能倒出去。这一版只管状态，不做勺内液面。</summary>
    public class Scoop : MonoBehaviour
    {
        public bool hasLiquid;
        public float scoopAmount = 0.22f;
        public float pourAmount = 0.2f;

        public bool TryScoop(LiquidContainer c)
        {
            if (hasLiquid || c == null || !c.HasLiquid) return false;
            c.Remove(scoopAmount);
            hasLiquid = true;
            return true;
        }

        public bool TryPour(LiquidContainer c)
        {
            if (!hasLiquid) return false;
            if (c != null) c.Add(pourAmount);
            hasLiquid = false;
            return true;
        }

        public string Status { get { return hasLiquid ? "勺里有浆" : "空勺"; } }
    }
}
