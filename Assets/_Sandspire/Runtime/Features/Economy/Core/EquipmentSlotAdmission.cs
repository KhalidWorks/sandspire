namespace Sandspire.Economy
{
    public static class EquipmentSlotAdmission
    {
        public const int Weapon = 0;
        public const int Armor = 1;
        public const int Amulet = 2;

        public static bool AllowsEquip(int requestedSlot, int? catalogSlot, bool owned)
        {
            return owned && catalogSlot.HasValue && requestedSlot == catalogSlot.Value
                && (requestedSlot == Weapon || requestedSlot == Armor || requestedSlot == Amulet);
        }
    }
}
