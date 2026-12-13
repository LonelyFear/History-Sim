using System;
using Godot;
using MessagePack;
public sealed partial class Vector2IFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, Vector2I>
{
    public void Initialize(MessagePackFormatterResolver resolver)
    {
        throw new NotImplementedException();
    }    
    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref Vector2I value)
    {
        var count = buffer.ReadArrayHeader(ref state);
        if (count != 2) throw new MessagePackSerializationException("Invalid Vec2 array length.");

        var x = buffer.ReadInt32();
        var y = buffer.ReadInt32();
        value = new Vector2I(x, y);
    }
    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, Vector2I value)
    {
        buffer.WriteArrayHeader(2);
        buffer.WriteInt32(value.X);
        buffer.WriteInt32(value.Y);
    }
}

public sealed partial class Vector2IFormatterFactory : MessagePackFormatterFactory
{
    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
        => type == typeof(Vector2I) ? new Vector2IFormatter<TWriteBuffer, TReadBuffer>() : null;
}