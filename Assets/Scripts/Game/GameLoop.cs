using System.Collections;
using MonsterRescue.Core;
using UnityEngine;

namespace MonsterRescue.Game
{
    /// <summary>
    /// The whole game flow from the design doc. Press Play in any scene and it runs:
    ///   Title (Play / How to Play) -> party intro (a friend collapses) -> the microgame loop -> Results -> Resources
    ///   -> Play Again (back to the intro) or Title Screen.
    /// Microgame loop: pick a random microgame (never the same twice in a row) -> command flash -> play
    ///   -> SAVED!/FAIL -> "What just happened" card -> next, until all 3 lives are gone.
    /// Scoring: 100 + 20 per second left, times the streak multiplier (x2 from 3 in a row, x3 from 6).
    /// Every 6 games the timers get about 10% shorter.
    /// Testing shortcut: number keys 1-6 force the next microgame (shown at the bottom while set).
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        private enum Phase
        {
            Title,
            HowToPlay,
            Intro,
            Command,
            Playing,
            Result,
            Card,
            Results,
            Resources
        }

        /// <summary>Intro: the friend collapses this many seconds in, then the goal text shows.</summary>
        private const float IntroCollapseAt = 2.0f;
        private const float IntroGoalSeconds = 4.0f;


        private RunStats stats;
        private Microgame current;
        private Phase phase;
        private int lastIndex = -1;
        private int forcedNext = -1;
        private bool justSpedUp;
        private float cardTimeLeft;
        private bool skipCard;
        private bool skipIntro;
        private bool introScratched;
        private int lastTickSecond = -1;
        private PartyScene party;
        private Screens.Choice choice = Screens.Choice.None;

        // Input is ignored on the frame a phase starts, so one key press can't skip two screens.
        private int phaseStartFrame;
        private float phaseStartTime;

        /// <summary>A new screen ignores keys and clicks this long, so one press can't skip two screens.</summary>
        private const float InputGuardSeconds = 0.25f;

        /// <summary>Number keys 1-6 pick the next microgame: in the Editor and development builds only, not on itch.</summary>
        private static bool TestShortcutsEnabled => Application.isEditor || Debug.isDebugBuild;

        public RunStats Stats => stats;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindAnyObjectByType<GameLoop>() != null)
            {
                return;
            }

            new GameObject("Game Loop").AddComponent<GameLoop>();
        }

        private void Start()
        {
            SetupCamera();
            StartCoroutine(RunLoop());
        }

        private static void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }

            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.98f, 0.90f, 0.78f); // warm party-room wall
        }

        private bool InputGuarded()
        {
            return Time.frameCount == phaseStartFrame || Time.unscaledTime - phaseStartTime < InputGuardSeconds;
        }

        private void SetPhase(Phase next)
        {
            phase = next;
            phaseStartFrame = Time.frameCount;
            phaseStartTime = Time.unscaledTime;
            choice = Screens.Choice.None;
        }

        private IEnumerator RunLoop()
        {
            while (true)
            {
                // Title screen over the dancing party. How to Play is handled in OnGUI.
                ShowParty(-1f);
                SetPhase(Phase.Title);
                Sound.Music(MusicTrack.Party);
                while (choice != Screens.Choice.Play)
                {
                    yield return null;
                }

                bool playAgain = true;
                while (playAgain)
                {
                    // Party intro: a friend collapses on the couch. Space or click skips.
                    ShowParty(IntroCollapseAt);
                    SetPhase(Phase.Intro);
                    skipIntro = false;
                    introScratched = false;
                    Sound.Music(MusicTrack.Party);
                    while (!skipIntro && party.Elapsed < IntroCollapseAt + IntroGoalSeconds)
                    {
                        yield return null;
                    }
                    ClearParty();

                    yield return PlayOneRun();

                    SetPhase(Phase.Results);
                    Sound.Music(MusicTrack.GameOver, 1.5f);
                    while (choice != Screens.Choice.Next)
                    {
                        yield return null;
                    }

                    SetPhase(Phase.Resources);
                    while (choice != Screens.Choice.PlayAgain && choice != Screens.Choice.TitleScreen)
                    {
                        yield return null;
                    }
                    playAgain = choice == Screens.Choice.PlayAgain;
                }
            }
        }

        private void ShowParty(float collapseAt)
        {
            ClearParty();
            party = PartyScene.Create(collapseAt);
        }

        private void ClearParty()
        {
            if (party != null)
            {
                Destroy(party.gameObject);
                party = null;
            }
        }

        private IEnumerator PlayOneRun()
        {
            stats = new RunStats();
            lastIndex = -1;
            justSpedUp = false;
            Sound.Music(MusicTrack.Rounds, 0.4f);

            while (stats.Lives > 0)
            {
                // 1. Pick and build the next microgame.
                int index = forcedNext >= 0 ? forcedNext : MicrogameCatalog.PickNext(lastIndex);
                forcedNext = -1;
                lastIndex = index;

                ClearMicrogame();
                var go = new GameObject("Microgame: " + MicrogameCatalog.All[index].name);
                current = MicrogameCatalog.All[index].create(go);
                current.Setup();

                // 2. Command flash.
                SetPhase(Phase.Command);
                Sound.Play(Sfx.Command);
                if (justSpedUp)
                {
                    Sound.Play(Sfx.Faster, 0.9f, 1f, 0.15f);
                }
                yield return new WaitForSeconds(GameTiming.CommandSeconds);
                justSpedUp = false;

                // 3. Play, with the timer shortened by the current speed.
                SetPhase(Phase.Playing);
                lastTickSecond = -1;
                current.Begin(current.BaseTime / stats.Speed);
                while (current.IsRunning)
                {
                    yield return null;
                }

                // 4. Score, lives, streak.
                if (current.Result == MicrogameResult.Success)
                {
                    stats.RecordSave(current.Objective, current.TimeLeft);
                }
                else
                {
                    stats.RecordFail(current.Objective);
                }

                Debug.Log($"[Monster Rescue] {current.Title}: {current.Result}, {current.TimeLeft:0.00} s left. " +
                          $"Score {stats.Score}, lives {stats.Lives}, streak {stats.Streak}, speed {stats.Speed:0.00}");

                // 5. Let the player see what happened, then the lesson card.
                SetPhase(Phase.Result);
                PlayResultSounds();
                yield return new WaitForSeconds(GameTiming.ResultSeconds);

                SetPhase(Phase.Card);
                Sound.Play(Sfx.CardOpen, 0.7f);
                skipCard = false;
                cardTimeLeft = GameTiming.CardSeconds;
                while (cardTimeLeft > 0f && !skipCard)
                {
                    cardTimeLeft -= Time.deltaTime;
                    yield return null;
                }

                // 6. Every 6 games the next round is faster.
                if (stats.FinishGame())
                {
                    justSpedUp = true;
                }
            }

            ClearMicrogame();
        }

        /// <summary>Small sound on/off button in the title screen's bottom-right corner. M does the same anywhere.</summary>
        private static void DrawSoundToggle()
        {
            string label = Sound.Muted ? "Sound: OFF  (M)" : "Sound: ON  (M)";
            float bw = UiKit.ButtonWidth("Sound: OFF  (M)", UiKit.ButtonKind.Choice);
            float bh = UiKit.ButtonHeight(UiKit.ButtonKind.Choice);
            var rect = new Rect(Screen.width - bw - UiKit.U(36f), Screen.height - bh - UiKit.U(36f), bw, bh);
            if (UiKit.Button(rect, label, UiKit.ButtonKind.Choice))
            {
                Sound.Muted = !Sound.Muted;
            }
        }

        /// <summary>SAVED!/FAIL sounds when a round ends.</summary>
        private void PlayResultSounds()
        {
            if (current.Result == MicrogameResult.Success)
            {
                Sound.Play(stats.LastMultiplier > 1 ? Sfx.Streak : Sfx.Saved);
                if (stats.LastEarnedBadge)
                {
                    Sound.Play(Sfx.Badge, 0.9f, 1f, 0.9f);
                }
                return;
            }

            // A wrong move buzzes; running out of time gongs. Then the fail jingle.
            Sound.Play(current.TimeLeft <= 0f ? Sfx.TimeUp : Sfx.WrongMove);
            Sound.Play(Sfx.Fail, 1f, 1f, 0.35f);
            if (stats.Lives <= 0)
            {
                Sound.StopMusic(1.2f); // last life gone: the party music fades out
            }
        }

        /// <summary>Sounds that follow the clock: the record scratch when the friend collapses, timer ticks.</summary>
        private void UpdateSoundCues()
        {
            if (phase == Phase.Intro && party != null && !introScratched && party.CollapseAt >= 0f && party.Elapsed >= party.CollapseAt)
            {
                introScratched = true;
                Sound.Play(Sfx.RecordScratch);
                Sound.StopMusic(0.15f);
            }

            // Tick each of the last 3 seconds.
            if (phase == Phase.Playing && current != null && current.IsRunning)
            {
                int second = Mathf.CeilToInt(current.TimeLeft);
                if (second <= 3 && second >= 1 && second != lastTickSecond)
                {
                    lastTickSecond = second;
                    Sound.Play(Sfx.TimerTick, 0.6f, 1f + (3 - second) * 0.12f);
                }
            }
        }

        private void ClearMicrogame()
        {
            if (current != null)
            {
                Destroy(current.gameObject);
                current = null;
            }
        }

        private void Update()
        {
            bool fresh = InputGuarded();
            bool skipPressed = !fresh && (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0));

            if (phase == Phase.Card && skipPressed)
            {
                skipCard = true;
                Sound.Play(Sfx.CardClose, 0.7f);
            }

            if (phase == Phase.Intro && skipPressed && party != null && party.Elapsed > 0.4f)
            {
                skipIntro = true;
            }

            UpdateSoundCues();

            // Testing shortcut: force the next microgame.
            for (int i = 0; TestShortcutsEnabled && i < MicrogameCatalog.All.Length && i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                {
                    forcedNext = i;
                }
            }
        }

        private void OnGUI()
        {
            float w = Screen.width;
            float h = Screen.height;

            if (DrawMenuScreens())
            {
                return;
            }

            if (stats == null || current == null)
            {
                return;
            }

            switch (phase)
            {
                case Phase.Command:
                    DrawCommand(w, h);
                    break;

                case Phase.Playing:
                    DrawTimerBar(w, h);
                    DrawHintPill(w, current.InputHint, UiKit.U(110f));
                    break;

                case Phase.Result:
                    DrawTimerBar(w, h);
                    DrawResult(w, h);
                    break;

                case Phase.Card:
                    LessonCard.Draw(current, cardTimeLeft / GameTiming.CardSeconds);
                    break;
            }

            if (phase != Phase.Card)
            {
                DrawHud(w, h);
            }

            DrawForcedNext(w, h);
        }

        /// <summary>Draws the title / how-to / intro / results / resources screens. Returns true if one was drawn.</summary>
        private bool DrawMenuScreens()
        {
            Screens.Choice picked = Screens.Choice.None;

            switch (phase)
            {
                case Phase.Title:
                    picked = Screens.DrawTitle();
                    DrawSoundToggle();
                    break;
                case Phase.HowToPlay:
                    picked = Screens.DrawHowToPlay();
                    break;
                case Phase.Intro:
                    if (party != null)
                    {
                        Screens.DrawIntroText(party);
                    }
                    break;
                case Phase.Results:
                    picked = Screens.DrawResults(stats);
                    break;
                case Phase.Resources:
                    picked = Screens.DrawResources();
                    break;
                default:
                    return false;
            }

            // Ignore input on the frame a screen opens, so one key press can't skip two screens.
            if (picked == Screens.Choice.None || InputGuarded())
            {
                return true;
            }

            if (phase == Phase.Title && picked == Screens.Choice.HowToPlay)
            {
                SetPhase(Phase.HowToPlay);
            }
            else if (phase == Phase.HowToPlay && picked == Screens.Choice.Back)
            {
                SetPhase(Phase.Title);
            }
            else
            {
                choice = picked; // the RunLoop coroutine picks this up
            }
            return true;
        }

        // Figma 05: lives top-left, timer bar top-centre, score top-right (yellow "x2" chip while a streak is on).
        private void DrawHud(float w, float h)
        {
            float d = UiKit.U(56f);
            float y = UiKit.U(36f) + d * 0.5f;
            for (int i = 0; i < GameTiming.StartingLives; i++)
            {
                UiKit.Life(new Vector2(UiKit.U(48f) + d * 0.5f + i * UiKit.U(70f), y), d, i < stats.Lives);
            }

            var scoreStyle = UiKit.Text(UiKit.Font.BodyBold, 72f, TextAnchor.MiddleRight, false); // Nunito: Titan One's 0 reads as a blob
            string score = stats.Score.ToString("N0");
            Vector2 scoreSize = UiKit.Measure(score, scoreStyle);
            var scoreRect = new Rect(w - UiKit.U(48f) - scoreSize.x, UiKit.U(26f), scoreSize.x, scoreSize.y);
            UiKit.Label(scoreRect, score, scoreStyle, UiKit.Ink);

            int multiplier = GameTiming.StreakMultiplier(stats.Streak);
            if (multiplier > 1)
            {
                var chipStyle = UiKit.Text(UiKit.Font.Display, 34f, TextAnchor.MiddleCenter, false);
                string chip = "x" + multiplier;
                Vector2 c = UiKit.Measure(chip, chipStyle);
                var chipRect = new Rect(scoreRect.x - UiKit.U(16f) - c.x - UiKit.U(32f), scoreRect.center.y - c.y * 0.5f - UiKit.U(6f), c.x + UiKit.U(32f), c.y + UiKit.U(12f));
                UiKit.Panel(chipRect, UiKit.Highlight, 14f, 4f, 5f);
                UiKit.Label(chipRect, chip, chipStyle, UiKit.Ink);
            }
        }

        // Figma "Timer Bar": green, turning red in the last third.
        private void DrawTimerBar(float w, float h)
        {
            float fraction = current.TimeLimit > 0f ? current.TimeLeft / current.TimeLimit : 0f;
            float width = Mathf.Min(UiKit.U(760f), w * 0.45f);
            var back = new Rect((w - width) * 0.5f, UiKit.U(48f), width, UiKit.U(40f));
            UiKit.Bar(back, fraction, fraction > 0.33f ? UiKit.Save : UiKit.Fail, UiKit.Paper);
        }

        // White pill with the hint under the timer.
        private static void DrawHintPill(float w, string text, float y)
        {
            var style = UiKit.Text(UiKit.Font.BodyBold, 30f, TextAnchor.MiddleCenter, false);
            Vector2 size = UiKit.Measure(text, style);
            var rect = new Rect((w - size.x) * 0.5f - UiKit.U(26f), y, size.x + UiKit.U(52f), size.y + UiKit.U(20f));
            UiKit.Pill(rect, UiKit.White, 4f, 0f);
            UiKit.Label(rect, text, style, UiKit.Ink);
        }

        // Figma 04: dimmed scene, big yellow outlined command, hint pill, "FASTER!" sticker every 6 games.
        private void DrawCommand(float w, float h)
        {
            UiKit.Dim(0.5f);
            var big = UiKit.Text(UiKit.Font.Display, 128f, TextAnchor.MiddleCenter, false);
            Vector2 size = UiKit.Measure(current.Command, big);
            var rect = new Rect((w - size.x) * 0.5f, h * 0.42f - size.y * 0.5f, size.x, size.y);
            UiKit.OutlinedLabel(rect, current.Command, big, UiKit.Highlight, 12f, 10f);
            DrawHintPill(w, current.InputHint, rect.yMax + UiKit.U(30f));

            if (justSpedUp)
            {
                var style = UiKit.Text(UiKit.Font.Display, 34f, TextAnchor.MiddleCenter, false);
                Vector2 s = UiKit.Measure("FASTER!", style);
                var sticker = new Rect(rect.xMax - s.x * 0.6f, rect.y - s.y - UiKit.U(10f), s.x + UiKit.U(60f), s.y + UiKit.U(20f));
                Matrix4x4 m = UiKit.BeginRotate(6f, sticker.center);
                UiKit.Pill(sticker, UiKit.Fail, 5f, 5f);
                UiKit.Label(sticker, "FASTER!", style, UiKit.White);
                UiKit.EndRotate(m);
            }
        }

        // Figma "Result Banner": paper card with a green or red stripe, headline and detail line.
        private void DrawResult(float w, float h)
        {
            bool won = current.Result == MicrogameResult.Success;
            string headline = won ? "SAVED!" : "FAIL"; // points go in the detail line: Titan One's zeros read as blobs
            string detail;
            if (won)
            {
                detail = stats.LastMultiplier > 1 ? $"{stats.Streak} in a row: points x{stats.LastMultiplier}" : $"{current.TimeLeft:0.0} seconds left";
                detail = $"+{stats.LastPoints} points   ·   " + detail;
                if (stats.LastEarnedBadge)
                {
                    detail += "   New badge: " + LearningObjectiveNames.Of(current.Objective);
                }
            }
            else
            {
                string reason = current.TimeLeft <= 0f ? "Time ran out" : current.WrongActionReason;
                detail = $"{reason}   ·   −1 life";
            }

            var headStyle = UiKit.Text(UiKit.Font.Display, 72f, TextAnchor.MiddleCenter, false);
            var detailStyle = UiKit.Text(UiKit.Font.BodyBold, 30f, TextAnchor.MiddleCenter);
            float bannerWidth = Mathf.Min(w * 0.9f, UiKit.U(980f));
            float headH = UiKit.Measure(headline, headStyle).y;
            float detailH = UiKit.HeightOf(detail, detailStyle, bannerWidth - UiKit.U(80f));
            float stripe = UiKit.U(14f);
            var banner = new Rect((w - bannerWidth) * 0.5f, UiKit.U(150f), bannerWidth, stripe + UiKit.U(18f) + headH + UiKit.U(4f) + detailH + UiKit.U(26f));

            UiKit.Panel(banner, UiKit.Paper, 32f, 5f, 8f);
            float s = Mathf.Max(2f, Mathf.Round(UiKit.U(5f)));
            UiKit.Fill(new Rect(banner.x + s, banner.y + s, banner.width - s * 2f, stripe), won ? UiKit.Save : UiKit.Fail, 24f);
            float y = banner.y + stripe + UiKit.U(18f);
            UiKit.Label(new Rect(banner.x, y, banner.width, headH), headline, headStyle, won ? UiKit.Save : UiKit.Fail);
            y += headH + UiKit.U(4f);
            UiKit.Label(new Rect(banner.x + UiKit.U(40f), y, banner.width - UiKit.U(80f), detailH), detail, detailStyle, UiKit.Ink);
        }

        private void DrawForcedNext(float w, float h)
        {
            if (forcedNext < 0)
            {
                return;
            }

            string text = $"TEST: next game will be {MicrogameCatalog.All[forcedNext].name}";
            float barHeight = GuiDraw.HeightOf(text, GuiDraw.Small, w * 0.96f) + GuiDraw.UnitHeight * 0.015f;
            var bar = new Rect(0, h - barHeight, w, barHeight);
            GuiDraw.Box(bar, new Color(0.15f, 0.12f, 0.18f, 0.92f));
            GuiDraw.Label(new Rect(w * 0.02f, bar.y, w * 0.96f, barHeight), text, GuiDraw.Small, new Color(1f, 1f, 1f, 0.9f));
        }
    }
}
