using BuildingBlocks.Shared.Services;

namespace HotelPMS.Tests.Shared
{
    // صلاحيات الموظف: التخزين والقراءة والقوالب
    public class StaffPermissionTests
    {
        [Fact]
        public void Parse_Null_ReturnsDefaultWithoutReports()
        {
            var keys = StaffPermission.Parse(null);

            Assert.Equal(StaffPermission.Default, keys);
            Assert.DoesNotContain(StaffPermission.Reports, keys);
        }

        [Fact]
        public void Parse_Empty_ReturnsNothing()
        {
            Assert.Empty(StaffPermission.Parse(""));
        }

        [Fact]
        public void Parse_DropsUnknownAndDuplicateKeys()
        {
            var keys = StaffPermission.Parse("frontdesk, hack,frontdesk ,reports");

            Assert.Equal(new[] { StaffPermission.FrontDesk, StaffPermission.Reports }, keys);
        }

        [Fact]
        public void Join_NormalizesOrdersAndFilters()
        {
            var stored = StaffPermission.Join(new[] { "REPORTS", "frontdesk", "admin", "Reports" });

            Assert.Equal("frontdesk,reports", stored);
        }

        [Fact]
        public void Join_Null_IsEmpty()
        {
            Assert.Equal(string.Empty, StaffPermission.Join(null));
        }

        [Fact]
        public void JoinThenParse_RoundTrips()
        {
            var keys = new[] { StaffPermission.Payments, StaffPermission.Housekeeping };

            var back = StaffPermission.Parse(StaffPermission.Join(keys));

            Assert.Equal(new[] { StaffPermission.Housekeeping, StaffPermission.Payments }, back);
        }

        [Fact]
        public void Presets_UseOnlyKnownKeys()
        {
            foreach (var preset in StaffPermission.Presets)
                Assert.All(preset.Value, key => Assert.True(StaffPermission.IsValid(key), $"{preset.Key}: {key}"));
        }

        [Fact]
        public void EveryPermission_HasNameAndIcon()
        {
            Assert.All(StaffPermission.All, p =>
            {
                Assert.False(string.IsNullOrWhiteSpace(p.Name));
                Assert.StartsWith("fas ", p.Icon);
            });
        }
    }
}
