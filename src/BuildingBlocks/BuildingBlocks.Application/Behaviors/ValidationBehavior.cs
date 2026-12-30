using System.Collections;
using System.ComponentModel.DataAnnotations;
using BuildingBlocks.Application.Messaging;
using ValidationException = BuildingBlocks.Domain.Exceptions.ValidationException;

namespace BuildingBlocks.Application.Behaviors
{
    // التحقق بنفس DataAnnotations الموجودة على الـ Dtos ([Required]، [MaxLength]، [Range]...)
    // يتحقق من الطلب نفسه ومن كل Dto بداخله (مستوى واحد) - فالـ Handler يستقبل بيانات سليمة دائماً
    // حتى لو جاء الطلب من غير الكنترولر (Hangfire، رسالة من خدمة أخرى، اختبار)
    public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            var errors = new Dictionary<string, string>();

            Validate(request, errors);

            foreach (var property in typeof(TRequest).GetProperties())
            {
                if (property.GetIndexParameters().Length > 0) continue;

                var type = property.PropertyType;
                if (type.IsValueType || type == typeof(string) || typeof(IEnumerable).IsAssignableFrom(type)) continue;

                var value = property.GetValue(request);
                if (value != null) Validate(value, errors);
            }

            if (errors.Count > 0)
                throw new ValidationException(errors);

            return next();
        }

        private static void Validate(object instance, Dictionary<string, string> errors)
        {
            var results = new List<ValidationResult>();
            if (Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true))
                return;

            foreach (var result in results)
            {
                var message = result.ErrorMessage ?? "قيمة غير صحيحة";
                var member = result.MemberNames.FirstOrDefault() ?? string.Empty;
                var key = member.Length == 0 ? "general" : char.ToLowerInvariant(member[0]) + member[1..];
                errors.TryAdd(key, message);
            }
        }
    }
}
