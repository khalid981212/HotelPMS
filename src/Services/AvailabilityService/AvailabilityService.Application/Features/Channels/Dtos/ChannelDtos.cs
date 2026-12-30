using System.ComponentModel.DataAnnotations;

namespace AvailabilityService.Application.Features.Channels.Dtos
{
    public class ChannelLinkDto
    {
        public int Id { get; set; }
        public int RoomTypeId { get; set; }
        public string RoomTypeName { get; set; } = null!;
        public int Channel { get; set; }
        public string ChannelName { get; set; } = null!;
        public string Name { get; set; } = null!;
        public string? ImportUrl { get; set; }
        public string ExportPath { get; set; } = null!;      // يُضاف لعنوان البوابة العام
        public bool IsActive { get; set; }
        public DateTime? LastSyncAt { get; set; }
        public int LastSyncStatus { get; set; }
        public string? LastError { get; set; }
        public int LastBlocks { get; set; }
        public int OverbookedNights { get; set; }
        public DateTime? LastExportAt { get; set; }
    }

    public class ChannelRoomTypeDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public int SellableRooms { get; set; }
    }

    public class ChannelsOverviewDto
    {
        public List<ChannelRoomTypeDto> RoomTypes { get; set; } = new();
        public List<ChannelLinkDto> Links { get; set; } = new();
        public IReadOnlyDictionary<int, string> Channels { get; set; } = null!;
    }

    public class ChannelLinkFormDto
    {
        public int? Id { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "اختر نوع الغرفة")] public int RoomTypeId { get; set; }
        [Range(1, 9)] public int Channel { get; set; } = 9;
        [Display(Name = "الاسم"), Required(ErrorMessage = "الاسم مطلوب"), MaxLength(100)] public string Name { get; set; } = string.Empty;
        [Display(Name = "رابط تقويم القناة"), MaxLength(1000)] public string? ImportUrl { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class ChannelSyncResultDto
    {
        public bool Ok { get; set; }
        public string Message { get; set; } = null!;
        public int Blocks { get; set; }
        public int OverbookedNights { get; set; }
    }
}
