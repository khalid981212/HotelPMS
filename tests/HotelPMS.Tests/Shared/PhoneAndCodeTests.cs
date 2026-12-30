using BuildingBlocks.Shared.Services;

namespace HotelPMS.Tests.Shared
{
    // أرقام الجوال والأرقام المقروءة ومستويات الولاء
    public class PhoneAndCodeTests
    {
        [Theory]
        [InlineData("٠٥٠ ١٢٣ ٤٥٦٧", "0501234567")]
        [InlineData("+966 (50) 123-4567", "+966501234567")]
        [InlineData("۰۵۰۱۲۳۴۵۶۷", "0501234567")]
        [InlineData("05+01", "0501")]
        [InlineData(null, "")]
        [InlineData("   ", "")]
        public void Normalize_ConvertsDigitsAndStripsSymbols(string? input, string expected)
        {
            Assert.Equal(expected, PhoneHelper.Normalize(input));
        }

        [Theory]
        [InlineData("0501234567", "966501234567")]
        [InlineData("+966501234567", "966501234567")]
        [InlineData("00905321234567", "905321234567")]
        [InlineData("+90 532 123 45 67", "905321234567")]
        public void ToWhatsApp_ReturnsInternationalDigits(string input, string expected)
        {
            Assert.Equal(expected, PhoneHelper.ToWhatsApp(input));
        }

        [Fact]
        public void WhatsAppLink_EncodesMessage()
        {
            var link = PhoneHelper.WhatsAppLink("0501234567", "مرحبا & أهلاً");

            Assert.StartsWith("https://wa.me/966501234567?text=", link);
            Assert.DoesNotContain(" ", link);
            Assert.DoesNotContain("&", link.Split("?text=")[1]);
        }

        [Fact]
        public void BookingNumber_HasPrefixDateAndUnambiguousCode()
        {
            var number = CodeGenerator.BookingNumber();

            Assert.Matches(@"^HB-\d{6}-[A-HJ-NP-Z2-9]{4}$", number);
            Assert.Contains(DateTime.UtcNow.ToString("yyMMdd"), number);
        }

        [Fact]
        public void Random_NeverUsesConfusingCharacters()
        {
            var sample = string.Concat(Enumerable.Range(0, 200).Select(_ => CodeGenerator.Random(10)));

            Assert.DoesNotContain('0', sample);
            Assert.DoesNotContain('O', sample);
            Assert.DoesNotContain('1', sample);
            Assert.DoesNotContain('I', sample);
        }

        [Theory]
        [InlineData(0, LoyaltyLevels.None)]
        [InlineData(1, LoyaltyLevels.None)]
        [InlineData(2, LoyaltyLevels.Level1)]
        [InlineData(4, LoyaltyLevels.Level1)]
        [InlineData(5, LoyaltyLevels.Level2)]
        [InlineData(14, LoyaltyLevels.Level2)]
        [InlineData(15, LoyaltyLevels.Level3)]
        [InlineData(100, LoyaltyLevels.Level3)]
        public void Loyalty_LevelFromStays(int stays, int level)
        {
            Assert.Equal(level, LoyaltyLevels.ForStays(stays));
        }

        [Fact]
        public void Loyalty_LevelsAreConsistent()
        {
            for (var level = LoyaltyLevels.Level1; level <= LoyaltyLevels.Level3; level++)
            {
                Assert.Equal(level, LoyaltyLevels.ForStays(LoyaltyLevels.StaysFor(level)));
                Assert.True(LoyaltyLevels.Percent(level) > LoyaltyLevels.Percent(level - 1));
            }
            Assert.Null(LoyaltyLevels.Next(LoyaltyLevels.Level3));
            Assert.Equal(0m, LoyaltyLevels.Percent(LoyaltyLevels.None));
        }
    }
}
