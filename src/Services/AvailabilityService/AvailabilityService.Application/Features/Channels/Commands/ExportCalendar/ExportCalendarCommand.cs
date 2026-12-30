using BuildingBlocks.Application.Messaging;

namespace AvailabilityService.Application.Features.Channels.Commands.ExportCalendar
{
    // تقويم الليالي غير المتاحة لرابط قناة (null = رابط غير موجود أو موقوف)
    // يُكتب وقت آخر قراءة (تعرف اللوحة أن القناة تقرأ الرابط فعلاً)
    public record ExportCalendarCommand(string Token) : ICommand<string?>;
}
