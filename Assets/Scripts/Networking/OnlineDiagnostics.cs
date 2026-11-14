using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Fusion;
using UnityEngine;
using UnityEngine.Profiling;

/// <summary>Read-only measurements. Adverse conditions are explicit development-build options only.</summary>
public sealed class OnlineDiagnostics : MonoBehaviour
{
    public string Phase {get;set;}="preparation";
    private double nextSample;
    private float previousRtt;
    public float RttMs {get;private set;}
    public float RttVariationMs {get;private set;}
    public float FrameMs {get;private set;}
    public float InputEchoMs {get;private set;}
    public float InBytesPerSecond {get;private set;}
    public float OutBytesPerSecond {get;private set;}
    private string path;
    private float bytesIn,bytesOut;
    private double sampledAt,lastCpu;
    private System.Diagnostics.Process process;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private bool visible;
    private void OnGUI()
    {
        if(!visible || OnlineSessionController.Instance?.GameplayRequested!=true)return;
        GUI.Box(new Rect(12,215,360,100),$"DIAGNÓSTICO LOCAL · F4\nRTT {RttMs:0} ms · frame {FrameMs:0.0} ms\nEco de entrada {InputEchoMs:0} ms\nCaptura → envío {GetComponent<OnlinePlayerInput>().CaptureWaitMs:0.0} ms");
    }
#endif
    public static string Argument(string name,string fallback="")=>Environment.GetCommandLineArgs().FirstOrDefault(s=>s.StartsWith(name+"="))?.Substring(name.Length+1)??fallback;
    public static NetworkProjectConfig Configuration()
    {
        var config=NetworkProjectConfig.Deserialize(NetworkProjectConfig.Serialize(NetworkProjectConfig.Global));
        OnlineResponseSettings.Configure(config);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        float Number(string key)=>float.TryParse(Argument(key,"0"),NumberStyles.Float,CultureInfo.InvariantCulture,out var value)?value:0;
        float delay=Mathf.Clamp(Number("--netDelayMs"),0,500),jitter=Mathf.Clamp(Number("--netJitterMs"),0,100),loss=Mathf.Clamp01(Number("--netLoss"));
        if(delay>0||jitter>0||loss>0)
        {
            var conditions=config.NetworkConditions;
            conditions.Enabled=true;conditions.DelayMin=conditions.DelayMax=delay*.001f;conditions.AdditionalJitter=jitter*.001f;
            conditions.LossChanceMin=conditions.LossChanceMax=loss;conditions.AdditionalLoss=0;
            Debug.Log($"ONLINE CONDITIONS SDK delay setting={delay}ms (SDK applies half per runner) additional jitter=0..{jitter}ms loss setting={loss}");
        }
#endif
        return config;
    }
    private void Start()
    {
        sampledAt=Time.realtimeSinceStartupAsDouble;process=System.Diagnostics.Process.GetCurrentProcess();lastCpu=process.TotalProcessorTime.TotalSeconds;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        string folder=Argument("--probeFolder");string peer=Argument("--combatProbe",Argument("--fullGameProbe"));
        if(folder!=""&&peer!="") {Directory.CreateDirectory(folder);path=Path.Combine(folder,peer+"-metrics.csv");File.WriteAllText(path,"time,rtt_ms,rtt_sample_variation_ms,input_echo_age_ms,frame_ms,unity_memory_bytes,process_working_set_bytes,cpu_machine_percent,in_bytes_s,out_bytes_s,phase\n");}
#endif
    }
    private void Update()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(UnityEngine.InputSystem.Keyboard.current?.f4Key.wasPressedThisFrame==true)visible=!visible;
#endif
        FrameMs=Mathf.Lerp(FrameMs,Time.unscaledDeltaTime*1000,.1f);
        var session=OnlineSessionController.Instance;var runner=session?.Runner;
        if(runner==null||!runner.IsRunning)return;
        if(runner.TryGetFusionStatistics(out var stats))
        {
            var snapshot=stats.CompleteSnapshot;
            bytesIn+=snapshot.InBandwidth;bytesOut+=snapshot.OutBandwidth;
        }
        double now=Time.realtimeSinceStartupAsDouble;
        if(now<nextSample)return;nextSample=now+.25;
        double elapsed=System.Math.Max(.001,now-sampledAt);sampledAt=now;
        InBytesPerSecond=bytesIn/(float)elapsed;OutBytesPerSecond=bytesOut/(float)elapsed;bytesIn=bytesOut=0;
        var remote=runner.IsServer?runner.ActivePlayers.FirstOrDefault(p=>p!=runner.LocalPlayer):runner.LocalPlayer;
        RttMs=(float)runner.GetPlayerRtt(remote)*1000;
        RttVariationMs=Mathf.Lerp(RttVariationMs,Mathf.Abs(RttMs-previousRtt),.25f);previousRtt=RttMs;
        var actor=session.GetComponent<OnlinePlayerInput>().Actor;
        InputEchoMs=actor!=null&&actor.Object!=null&&actor.Object.IsValid&&actor.InputStamp>0?(Time.realtimeSinceStartup-actor.InputStamp)*1000:0;
        if(path!=null)
        {
            process.Refresh();double cpu=process.TotalProcessorTime.TotalSeconds;
            double percent=(cpu-lastCpu)/elapsed/Environment.ProcessorCount*100;lastCpu=cpu;
            File.AppendAllText(path,FormattableString.Invariant($"{now:F3},{RttMs:F2},{RttVariationMs:F2},{InputEchoMs:F2},{FrameMs:F2},{Profiler.GetTotalAllocatedMemoryLong()},{process.WorkingSet64},{percent:F2},{InBytesPerSecond:F0},{OutBytesPerSecond:F0},{Phase}\n"));
        }
    }
    private void OnDestroy()=>process?.Dispose();
}
