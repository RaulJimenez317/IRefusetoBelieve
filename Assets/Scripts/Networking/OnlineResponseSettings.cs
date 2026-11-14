using Fusion;

/// <summary>Session-local transport policy. The project asset and native Rigidbody clock stay unchanged.</summary>
public static class OnlineResponseSettings
{
    public static bool BufferedOwnedPose {get;}=
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        OnlineDiagnostics.Argument("--netBufferedOwnedPose")=="1";
#else
        false;
#endif
    public static bool LegacyTiming {get;}=
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        OnlineDiagnostics.Argument("--netLegacyTiming")=="1";
#else
        false;
#endif
    public static void Configure(NetworkProjectConfig config)
    {
        if(LegacyTiming)return;
        var selection=config.Simulation.TickRateSelection;
        // Index zero is the full send rate for the selected simulation rate.
        selection.ClientSendIndex=0;selection.ServerSendIndex=0;
        config.Simulation.TickRateSelection=TickRate.Get(selection.Client).ClampSelection(selection);
    }
}
