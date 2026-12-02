using System;

namespace DefenceAI.Domain
{
    public readonly struct ResourceAmount
    {
        public long Gold { get; }
        public long Wood { get; }
        public long Stone { get; }

        public ResourceAmount(long gold, long wood, long stone)
        {
            if (gold < 0 || wood < 0 || stone < 0) throw new ArgumentOutOfRangeException(nameof(gold));
            Gold = gold; Wood = wood; Stone = stone;
        }

        public bool CanAfford(ResourceAmount cost) => Gold >= cost.Gold && Wood >= cost.Wood && Stone >= cost.Stone;
        public ResourceAmount Subtract(ResourceAmount cost) =>
            new ResourceAmount(checked(Gold - cost.Gold), checked(Wood - cost.Wood), checked(Stone - cost.Stone));
        public ResourceAmount Add(ResourceAmount value) =>
            new ResourceAmount(checked(Gold + value.Gold), checked(Wood + value.Wood), checked(Stone + value.Stone));
    }
}
