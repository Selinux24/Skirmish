namespace Engine
{
    /// <summary>
    /// Buffer write error handler delegate.
    /// Subscribers can react to buffer write failures: retry the write, reload resources or exit the game
    /// </summary>
    /// <param name="sender">Sender</param>
    /// <param name="e">Event arguments</param>
    public delegate void BufferWriteErrorHandler(object sender, BufferWriteErrorEventArgs e);
}