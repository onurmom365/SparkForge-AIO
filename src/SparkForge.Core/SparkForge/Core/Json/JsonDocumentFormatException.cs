using System;

namespace SparkForge.Core.Json;

public sealed class JsonDocumentFormatException : Exception
{
    public JsonDocumentFormatException(string message)
        : base(message)
    {
    }

    public JsonDocumentFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
