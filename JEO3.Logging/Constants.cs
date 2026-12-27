namespace JEO3.Logging
{
    internal class Constants
    {
        internal static string GenericExceptionPrefix = "Exception encountered. Detail: ";

        internal static string[] ExceptionIgnoreMessageFragments = new string[]
        {
            "A task was canceled.",
            "The operation was canceled.",
            "JavaScript interop calls cannot be issued at this time",
            "Received an unexpected EOF or 0 bytes from the transport stream.",
            "Unable to read data from the transport connection: An existing connection was forcibly closed by the remote host..",
            "Unable to read data from the transport connection: The I/O operation has been aborted because of either a thread exit or an application request..",
            "Could not load file or assembly 'Microsoft.VisualStudio.DebuggerVisualizers"
        }.Select(v => v.ToLower()).ToArray();

    }
}
