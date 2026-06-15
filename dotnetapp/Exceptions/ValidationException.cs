using System;

namespace dotnetapp.Exceptions
{
    public sealed class ValidationException : Exception
    {
        public string? FieldName { get; }

        public ValidationException(string message) : base(message)
        {
        }

        public ValidationException(string message, string? fieldName) : base(message)
        {
            FieldName = fieldName;
        }
    }
}
