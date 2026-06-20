using System.Collections.Generic;
using UnityEngine;

public enum DirectorAction
{
    None,
    Patrol,
    LightsOut,
    Corrupt,
    Mercy,
    Taunt
}

public sealed class BunkerDirector
{
    public struct Snapshot
    {
        public float hpFrac;
        public float o2Frac;
        public int depth;
        public bool inSafeField;
        public bool patrolBias;

        public Snapshot(float hpFrac, float o2Frac, int depth, bool inSafeField, bool patrolBias)
        {
            this.hpFrac = hpFrac;
            this.o2Frac = o2Frac;
            this.depth = depth;
            this.inSafeField = inSafeField;
            this.patrolBias = patrolBias;
        }
    }

    private readonly float baseCadence;
    private readonly float threatGap;

    private float _sinceThreat = 999f;
    private float _sinceEval = 0f;
    private float _elapsed = 0f;
    private readonly Dictionary<DirectorAction, float> _cooldowns = new Dictionary<DirectorAction, float>();

    private static readonly Dictionary<DirectorAction, float> CooldownDurations = new Dictionary<DirectorAction, float>
    {
        { DirectorAction.Patrol, 28f },
        { DirectorAction.LightsOut, 42f },
        { DirectorAction.Corrupt, 46f },
        { DirectorAction.Mercy, 70f },
        { DirectorAction.Taunt, 13f }
    };

    public BunkerDirector(float cadence = 16f, float threatGap = 16f)
    {
        this.baseCadence = cadence;
        this.threatGap = threatGap;
        Reset();
    }

    public void Reset()
    {
        _sinceThreat = 999f;
        _sinceEval = 0f;
        _elapsed = 0f;
        _cooldowns.Clear();
    }

    public void NotifyThreat()
    {
        _sinceThreat = 0f;
    }

    public DirectorAction Tick(float dt, Snapshot snapshot)
    {
        _sinceThreat += dt;
        _sinceEval += dt;
        _elapsed += dt;

        float cadence = snapshot.patrolBias ? baseCadence * 0.7f : baseCadence;
        if (_sinceEval < cadence) return DirectorAction.None;
        _sinceEval = 0f;

        DirectorAction action = ChooseAction(snapshot);
        if (action == DirectorAction.None) return DirectorAction.None;

        float lastTime = 0f;
        _cooldowns.TryGetValue(action, out lastTime);
        float duration = CooldownDurations.ContainsKey(action) ? CooldownDurations[action] : 20f;

        if (lastTime > 0f && _elapsed - lastTime < duration) return DirectorAction.None;
        _cooldowns[action] = _elapsed;

        // Hostile actions reset the threat timer so the director breathes afterward.
        if (action == DirectorAction.Patrol || action == DirectorAction.LightsOut || action == DirectorAction.Corrupt)
        {
            _sinceThreat = 0f;
        }

        return action;
    }

    private DirectorAction ChooseAction(Snapshot snapshot)
    {
        if (snapshot.inSafeField) return DirectorAction.None;

        // Struggling (ease): never pile on, occasionally throw a bone.
        if (snapshot.hpFrac <= 0.34f)
        {
            return Random.value < 0.3f ? DirectorAction.Mercy : DirectorAction.None;
        }

        // Recently pressured → let the moment breathe (rare taunt only).
        if (_sinceThreat < threatGap)
        {
            return Random.value < 0.12f ? DirectorAction.Taunt : DirectorAction.None;
        }

        // Healthy + quiet → escalate with depth (greed) and run length.
        float escalation = Mathf.Clamp01(snapshot.depth / 40f) * 0.6f + Mathf.Clamp01(_elapsed / 240f) * 0.4f;
        float r = Random.value;
        float patrolP = 0.4f + 0.18f * escalation + (snapshot.patrolBias ? 0.18f : 0f);

        if (r < patrolP) return DirectorAction.Patrol;
        if (r < patrolP + 0.22f) return DirectorAction.Taunt;

        return DirectorAction.None;
    }
}
