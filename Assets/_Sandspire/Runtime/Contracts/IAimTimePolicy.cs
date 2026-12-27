namespace Sandspire.Contracts
{
    public interface IAimTimePolicy
    {
        // Input is elapsed seconds admitted after pause, hit-stop and the frame clamp.
        // Return finite seconds in [0, admittedElapsedSeconds] to accumulate before fixed stepping.
        double ConvertAdmittedSeconds(double admittedElapsedSeconds);
    }
}
