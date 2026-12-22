using Sandspire.Economy;

namespace Sandspire.Editor
{
    public static class EquipmentSlotAdmissionPreview
    {
        public static bool AllowsEquip(int requestedSlot, int? catalogSlot, bool owned)
        {
            return EquipmentSlotAdmission.AllowsEquip(requestedSlot, catalogSlot, owned);
        }
    }
}
