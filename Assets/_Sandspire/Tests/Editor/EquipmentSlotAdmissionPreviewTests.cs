using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class EquipmentSlotAdmissionPreviewTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void OwnedMatchingSlot_AllowsEquip(int slot)
        {
            Assert.That(EquipmentSlotAdmissionPreview.AllowsEquip(slot, slot, true), Is.EqualTo(true));
        }

        [TestCase(0, 1)]
        [TestCase(0, 2)]
        [TestCase(1, 0)]
        [TestCase(1, 2)]
        [TestCase(2, 0)]
        [TestCase(2, 1)]
        public void OwnedCrossSlot_DeniesEquip(int requested, int catalog)
        {
            Assert.That(EquipmentSlotAdmissionPreview.AllowsEquip(requested, catalog, true), Is.EqualTo(false));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void UnownedMatchingSlot_DeniesEquip(int slot)
        {
            Assert.That(EquipmentSlotAdmissionPreview.AllowsEquip(slot, slot, false), Is.EqualTo(false));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void UnknownItem_DeniesEquip(int slot)
        {
            Assert.That(EquipmentSlotAdmissionPreview.AllowsEquip(slot, null, true), Is.EqualTo(false));
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(-1, -1)]
        [TestCase(3, 2)]
        [TestCase(2, 3)]
        [TestCase(3, 3)]
        public void InvalidSlot_DeniesEquip(int requested, int catalog)
        {
            Assert.That(EquipmentSlotAdmissionPreview.AllowsEquip(requested, catalog, true), Is.EqualTo(false));
        }
    }
}
