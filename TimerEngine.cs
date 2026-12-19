using System;

enum Phase { Focus, Break }
enum TimerState { Idle, Running, Paused }
sealed class TimerEngine {
    readonly Func<long> now;
    long deadline, remaining, activeDuration;
    public int FocusMinutes {get;private set;}
    public int BreakMinutes {get;private set;}
    public Phase Phase {get;private set;}
    public TimerState State {get;private set;}
    public Phase? Completed {get;private set;}
    public TimerEngine(Func<long> clock,int focus,int rest) {
        now=clock; Configure(focus,rest); Select(Phase.Focus);
    }
    public static bool Valid(int minutes) {return minutes>=1 && minutes<=180;}
    long Duration {get{return (Phase==Phase.Focus?FocusMinutes:BreakMinutes)*60000L;}}
    public void Configure(int focus,int rest) {
        if(!Valid(focus)||!Valid(rest))throw new ArgumentOutOfRangeException("minutes");
        FocusMinutes=focus;BreakMinutes=rest;
        if(State==TimerState.Idle && !Completed.HasValue)remaining=Duration;
    }
    public long FocusDurationMillis {get{return Phase==Phase.Focus&&State!=TimerState.Idle?activeDuration:0;}}
    public long FocusElapsedMillis {get{return Math.Max(0,FocusDurationMillis-Remaining);}}
    public double FocusRemainingFraction {get{return Phase==Phase.Focus && State!=TimerState.Idle && activeDuration>0?Math.Max(0,Math.Min(1,Remaining/(double)activeDuration)):0;}}
    public long Remaining {get{return State==TimerState.Running?Math.Max(0,deadline-now()):remaining;}}
    public bool Tick() {
        if(State!=TimerState.Running || now()<deadline)return false;
        Completed=Phase;Phase=Phase==Phase.Focus?Phase.Break:Phase.Focus;
        State=TimerState.Idle;remaining=0;return true;
    }
    public void Select(Phase phase) {
        if(State!=TimerState.Idle)return;
        Phase=phase;Completed=null;remaining=Duration;
    }
    public void Start() {
        if(State==TimerState.Running)return;
        if(State==TimerState.Idle){remaining=Duration;activeDuration=remaining;Completed=null;}
        deadline=now()+remaining;State=TimerState.Running;
    }
    public bool Pause() {
        if(State!=TimerState.Running)return false;
        long snapshot=now();
        if(snapshot>=deadline)return Tick();
        remaining=deadline-snapshot;State=TimerState.Paused;return false;
    }
    public void Reset() {State=TimerState.Idle;Completed=null;remaining=Duration;}
    public static string Format(long millis) {
        long seconds=(Math.Max(0,millis)+999)/1000;
        return seconds>=3600?String.Format("{0}:{1:00}:{2:00}",seconds/3600,(seconds/60)%60,seconds%60):String.Format("{0:00}:{1:00}",seconds/60,seconds%60);
    }
}
