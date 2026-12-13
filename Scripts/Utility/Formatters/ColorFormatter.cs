using System;
using Godot;
using MessagePack;
public sealed partial class ColorFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, Color>
{
    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, Color color)
    {
        buffer.WriteString(color.ToHtml(true));
    }
    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref Color color)
    {
        color = Color.FromHtml(buffer.TryReadNil() ? default : buffer.ReadString());
    }    
    public void Initialize(MessagePackFormatterResolver resolver) { }
}

public sealed partial class ColorFormatterFactory : MessagePackFormatterFactory
{
    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
        => type == typeof(Color) ? new ColorFormatter<TWriteBuffer, TReadBuffer>() : null;
}