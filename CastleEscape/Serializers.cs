using System.Runtime.Serialization;
using System.Text;
using System.Xml;

namespace CastleEscape;

// ADAPTER: two different .NET serializers get the same interface
public interface IMessageSerializer
{
    string ContentType { get; }
    string Serialize<T>(T value);
    T Deserialize<T>(string text);
}

public class JsonMessageSerializerAdapter : IMessageSerializer
{
    public string ContentType => "application/json";

    public string Serialize<T>(T value)
    {
        return System.Text.Json.JsonSerializer.Serialize(value, ContentLoader.JsonOptions);
    }

    public T Deserialize<T>(string text)
    {
        return System.Text.Json.JsonSerializer.Deserialize<T>(text, ContentLoader.JsonOptions);
    }
}

public class XmlMessageSerializerAdapter : IMessageSerializer
{
    public string ContentType => "application/xml";

    public string Serialize<T>(T value)
    {
        var serializer = new DataContractSerializer(typeof(T));
        var text = new StringBuilder();
        using (var writer = XmlWriter.Create(text, new XmlWriterSettings { OmitXmlDeclaration = true }))
        {
            serializer.WriteObject(writer, value);
        }
        return text.ToString();
    }

    public T Deserialize<T>(string text)
    {
        var serializer = new DataContractSerializer(typeof(T));
        using var reader = XmlReader.Create(new StringReader(text));
        return (T)serializer.ReadObject(reader);
    }
}

public static class MessageSerializers
{
    public static IMessageSerializer Choose(string format, string accept)
    {
        if (format == "xml") return new XmlMessageSerializerAdapter();
        if (format == "json") return new JsonMessageSerializerAdapter();
        if (accept != null && accept.Contains("application/xml")) return new XmlMessageSerializerAdapter();
        return new JsonMessageSerializerAdapter();
    }
}
