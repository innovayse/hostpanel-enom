namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>
/// A readable stream of a fixed number of identical bytes that cannot seek, so an HTTP content over it has no length of
/// its own, and that counts the bytes read from it, so a test can see how much of a body was consumed.
/// </summary>
internal sealed class CountingStream : Stream
{
    /// <summary>The byte every read returns.</summary>
    private const byte Fill = (byte)'a';

    /// <summary>The number of bytes the stream holds.</summary>
    private readonly long _size;

    /// <summary>Initializes the stream.</summary>
    /// <param name="size">The number of bytes the stream holds.</param>
    public CountingStream(long size)
    {
        _size = size;
    }

    /// <summary>Gets the number of bytes read so far.</summary>
    public long BytesRead { get; private set; }

    /// <inheritdoc/>
    public override bool CanRead => true;

    /// <inheritdoc/>
    public override bool CanSeek => false;

    /// <inheritdoc/>
    public override bool CanWrite => false;

    /// <inheritdoc/>
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count)
    {
        var granted = (int)Math.Min(count, _size - BytesRead);
        Array.Fill(buffer, Fill, offset, granted);
        BytesRead += granted;
        return granted;
    }

    /// <inheritdoc/>
    public override void Flush()
    {
    }

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }
}
