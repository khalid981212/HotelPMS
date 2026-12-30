namespace BuildingBlocks.Domain.Exceptions
{
    public class BusinessException : Exception
    {
        public BusinessException(string message) : base(message)
        {
        }
    }

    public class NotFoundException : Exception
    {
        public NotFoundException(string message) : base(message)
        {
        }
    }

    public class ForbiddenException : Exception
    {
        public ForbiddenException(string message) : base(message)
        {
        }
    }

    // أخطاء التحقق من الـ Command/Query - تتحول في الـ Api إلى 400 مع خريطة الحقول (data.fields)
    public class ValidationException : Exception
    {
        public IReadOnlyDictionary<string, string> Errors { get; }

        public ValidationException(IReadOnlyDictionary<string, string> errors)
            : base(errors.Values.FirstOrDefault() ?? "البيانات المرسلة غير صحيحة")
        {
            Errors = errors;
        }
    }
}
