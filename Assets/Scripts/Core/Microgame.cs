using System;
using UnityEngine;

namespace MonsterRescue.Core
{
    public enum MicrogameResult
    {
        None,
        Success,
        Fail
    }

    /// <summary>The four learning objectives from the design doc. Each one earns a Rescue Badge.</summary>
    public enum LearningObjective
    {
        SpotTheSigns,
        GiveNarcanFast,
        ProtectAndCall,
        CantTellByLooking
    }

    public static class LearningObjectiveNames
    {
        public static string Of(LearningObjective objective)
        {
            switch (objective)
            {
                case LearningObjective.SpotTheSigns: return "Spot the signs";
                case LearningObjective.GiveNarcanFast: return "Give Narcan fast";
                case LearningObjective.ProtectAndCall: return "Protect and call";
                case LearningObjective.CantTellByLooking: return "You can't tell by looking";
                default: return objective.ToString();
            }
        }
    }

    /// <summary>
    /// Base class for every 5 to 10 second microgame.
    /// A microgame builds its own scene objects in OnBegin, then calls Succeed() or Fail().
    /// The timer runs out on its own and counts as a fail.
    /// </summary>
    public abstract class Microgame : MonoBehaviour
    {
        /// <summary>Name shown in menus and on the results screen, e.g. "Spot the Signs".</summary>
        public abstract string Title { get; }

        /// <summary>One-line command flashed before play, e.g. "SPOT IT!".</summary>
        public abstract string Command { get; }

        /// <summary>Which input to use, shown under the command, e.g. "Click".</summary>
        public abstract string InputHint { get; }

        /// <summary>Which learning objective this microgame practises.</summary>
        public abstract LearningObjective Objective { get; }

        /// <summary>"What just happened" line after a win: why the action works.</summary>
        public abstract string SuccessLesson { get; }

        /// <summary>"What just happened" line after a fail: the right move and the sign that was missed.</summary>
        public abstract string FailLesson { get; }

        /// <summary>Short reason shown under FAIL, e.g. "That friend was just asleep". Time-outs are handled for you.</summary>
        public virtual string WrongActionReason => "Wrong move";

        /// <summary>Seconds allowed at normal speed (design doc: 5 to 10).</summary>
        public virtual float BaseTime => 7f;

        public float TimeLimit { get; private set; }
        public float TimeLeft { get; private set; }
        public bool IsRunning { get; private set; }
        public MicrogameResult Result { get; private set; } = MicrogameResult.None;

        /// <summary>Raised once, when the microgame is won, lost or times out.</summary>
        public event Action<Microgame> Finished;

        /// <summary>Builds the microgame's objects. Call once, before Begin.</summary>
        public void Setup()
        {
            OnSetup();
        }

        /// <summary>Starts the timer and accepts input.</summary>
        public void Begin(float timeLimit)
        {
            TimeLimit = Mathf.Max(0.5f, timeLimit);
            TimeLeft = TimeLimit;
            Result = MicrogameResult.None;
            IsRunning = true;
            OnBegin();
        }

        protected abstract void OnSetup();
        protected virtual void OnBegin() { }
        protected virtual void OnEnd(MicrogameResult result) { }

        protected virtual void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                Fail();
            }
        }

        protected void Succeed()
        {
            End(MicrogameResult.Success);
        }

        protected void Fail()
        {
            End(MicrogameResult.Fail);
        }

        private void End(MicrogameResult result)
        {
            if (!IsRunning)
            {
                return;
            }

            IsRunning = false;
            Result = result;
            OnEnd(result);
            Finished?.Invoke(this);
        }
    }
}
