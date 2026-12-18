using MonsterRescue.Core;
using UnityEngine;

namespace MonsterRescue.Microgames.CallForHelp
{
    /// <summary>
    /// Learning objective: protect and call.
    /// A friend is passed out on the couch. A phone is on screen.
    /// Win: click 9, 1, 1 on the phone's keypad. (Changed from typing after playtesting: typing was too easy.)
    /// Lose: click any other key (including * and #), click "Let them sleep it off", or time runs out.
    /// The keyboard is not used.
    /// </summary>
    public class CallForHelpGame : Microgame
    {
        private static readonly string Number = "911";
        private static readonly string[] KeyLabels = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "*", "0", "#" };

        private static readonly Color PhoneColor = new Color(0.18f, 0.16f, 0.22f);
        private static readonly Color ScreenColor = new Color(0.85f, 0.95f, 1.0f);
        private static readonly Color KeyColor = new Color(0.92f, 0.92f, 0.95f);
        private static readonly Color KeyGood = new Color(0.30f, 0.85f, 0.40f);
        private static readonly Color KeyBad = new Color(0.95f, 0.30f, 0.30f);
        private static readonly Color OverdoseBody = new Color(0.62f, 0.66f, 0.72f);
        private static readonly Color BlueLips = new Color(0.30f, 0.45f, 0.95f);
        private static readonly Color Ink = new Color(0.15f, 0.12f, 0.18f);

        // Kept below world y = 2.5 so the timer, hint and SAVED!/FAIL text at the top never cover it.
        private static readonly Vector2 PhoneCenter = new Vector2(3.6f, -1.0f);
        private static readonly Vector2 ScreenOffset = new Vector2(0f, 2.2f);
        private static readonly Vector2 FriendPosition = new Vector2(-3.8f, -1.6f);

        private const float FlashSeconds = 0.25f;

        private static readonly Color KeyHover = new Color(0.78f, 0.82f, 0.92f);

        private readonly SpriteRenderer[] keys = new SpriteRenderer[12];
        private readonly PhoneKey[] keyButtons = new PhoneKey[12];
        private readonly float[] flashUntil = new float[12];
        private readonly Color[] flashColor = new Color[12];

        private string typed = "";
        private string wrongReason = "Wrong number";
        private bool calling;

        // Drawn phone (props/phone_keypad*.png, 162 x 310 px). Button centres measured on the drawing.
        private const float PhoneHeight = 6.2f;
        private const float PhonePixelsWide = 162f;
        private const float PhonePixelsHigh = 310f;
        private static readonly float[] KeyPixelX = { 40f, 80f, 120f };
        private static readonly float[] KeyPixelY = { 99f, 139f, 179f, 219f };
        private static readonly Color KeyHoverTint = new Color(0.55f, 0.75f, 1f, 0.45f);
        private SpriteRenderer phoneArt;

        public override string Title => "Call for Help";
        public override string Command => "CALL!";
        public override string InputHint => "Click 9-1-1 on the phone";
        public override float BaseTime => 5f;
        public override LearningObjective Objective => LearningObjective.ProtectAndCall;

        public override string SuccessLesson =>
            "Call 911 right away, even if you're not sure. Most states have Good Samaritan laws that protect people who call for help.";

        public override string FailLesson =>
            "Don't wait or let them sleep it off. Call 911 right away, even if you're not sure. Fast help saves lives.";

        public override string WrongActionReason => wrongReason;

        protected override void OnSetup()
        {
            BuildRoom();
            BuildFriend();
            BuildPhone();
        }

        protected override void OnEnd(MicrogameResult result)
        {
            // On a save, keep "911" on the screen for a beat (so the last press registers), then show "Calling 911...".
            if (result == MicrogameResult.Success)
            {
                callingAt = Time.time + DialledPauseSeconds;
            }
        }

        /// <summary>How long "911" stays on the phone after the last press before it switches to "Calling 911...".</summary>
        private const float DialledPauseSeconds = 0.7f;
        private float callingAt = -1f;

        // The drawn phone shows what has been dialled: phone_keypad, _9, _91, _911.
        private void ShowDialled()
        {
            if (phoneArt == null)
            {
                return;
            }

            string key = typed.Length == 0 ? "phone_keypad" : "phone_keypad_" + typed;
            ArtSprites.Swap(phoneArt, key, new Vector2(0.5f, 0.5f));
        }

        protected override void Update()
        {
            base.Update();
            RefreshKeyColors();

            if (callingAt > 0f && Time.time >= callingAt)
            {
                callingAt = -1f;
                calling = true;
                Sound.Play(Sfx.PhoneRing);
                ArtSprites.Swap(phoneArt, "phone", new Vector2(0.5f, 0.5f)); // blank screen with "Calling 911..."
            }
        }

        private void OnKeyClicked(PhoneKey key)
        {
            if (!IsRunning)
            {
                return;
            }

            int keyIndex = key.Index;
            char digit = key.Digit;
            Sound.KeyTone(digit);
            char expected = Number[typed.Length];

            if (digit == expected)
            {
                typed += digit;
                ShowDialled();
                Flash(keyIndex, KeyGood);
                if (typed.Length == Number.Length)
                {
                    Succeed();
                }
            }
            else
            {
                typed += digit;
                Flash(keyIndex, KeyBad);
                wrongReason = "Wrong number";
                Fail();
            }
        }

        private void Flash(int keyIndex, Color color)
        {
            flashUntil[keyIndex] = Time.time + FlashSeconds;
            flashColor[keyIndex] = color;
        }

        private void RefreshKeyColors()
        {
            for (int i = 0; i < keys.Length; i++)
            {
                if (Time.time < flashUntil[i])
                {
                    Color flash = flashColor[i];
                    if (phoneArt != null)
                    {
                        flash.a = 0.6f; // tint over the drawn button
                    }
                    keys[i].color = flash;
                }
                else
                {
                    bool hovered = IsRunning && keyButtons[i].Hovered;
                    if (phoneArt != null)
                    {
                        keys[i].color = hovered ? KeyHoverTint : Color.clear; // drawn buttons show through
                    }
                    else
                    {
                        keys[i].color = hovered ? KeyHover : KeyColor;
                    }
                }
            }
        }

        private void BuildRoom()
        {
            PlaceholderArt.Shape("Floor", transform, PlaceholderArt.Square, new Color(0.78f, 0.66f, 0.50f),
                new Vector2(0f, -4.8f), new Vector2(20f, 1.2f), 0);

            // Drawn couch standing on the floor; blocks if the drawing is missing.
            if (ArtSprites.Place("Couch", transform, "couch", new Vector2(0.5f, 0f),
                    new Vector2(-3.8f, -4.2f), 3.15f, 1) != null)
            {
                return;
            }

            PlaceholderArt.Shape("Couch Back", transform, PlaceholderArt.Square, new Color(0.55f, 0.32f, 0.25f),
                new Vector2(-3.8f, -1.2f), new Vector2(6f, 2.6f), 1);
            PlaceholderArt.Shape("Couch Seat", transform, PlaceholderArt.Square, new Color(0.45f, 0.25f, 0.20f),
                new Vector2(-3.8f, -3.0f), new Vector2(6.6f, 1.2f), 20);
        }

        private void BuildFriend()
        {
            Vector2 f = FriendPosition;

            // Hand-drawn monster in trouble, slumped on the couch. Falls back to shapes if the art is missing.
            if (MonsterArt.HasArt &&
                MonsterView.Create("Friend", transform, MonsterArt.PickDifferent(1)[0], MonsterAnim.Trouble,
                    f + new Vector2(0f, -1.05f), 2.1f, 10) != null)
            {
                return;
            }

            PlaceholderArt.Shape("Friend Body", transform, PlaceholderArt.Circle, OverdoseBody,
                f, new Vector2(1.8f, 2.1f), 10);
            PlaceholderArt.Shape("Friend Eye L", transform, PlaceholderArt.Square, Ink,
                f + new Vector2(-0.35f, 0.45f), new Vector2(0.35f, 0.07f), 12);
            PlaceholderArt.Shape("Friend Eye R", transform, PlaceholderArt.Square, Ink,
                f + new Vector2(0.35f, 0.45f), new Vector2(0.35f, 0.07f), 12);
            PlaceholderArt.Shape("Friend Lips", transform, PlaceholderArt.Circle, BlueLips,
                f + new Vector2(0f, 0.08f), new Vector2(0.38f, 0.22f), 12);
        }

        private void BuildPhone()
        {
            Vector2 p = PhoneCenter;

            // Drawn phone with keypad (props/phone_keypad.png). The clickable keys sit invisibly on the drawn buttons.
            phoneArt = ArtSprites.Place("Phone", transform, "phone_keypad", new Vector2(0.5f, 0.5f), p, PhoneHeight, 30);
            if (phoneArt == null)
            {
                PlaceholderArt.Shape("Phone", transform, PlaceholderArt.Square, PhoneColor,
                    p, new Vector2(3.6f, 6.2f), 30);
                PlaceholderArt.Shape("Phone Screen", transform, PlaceholderArt.Square, ScreenColor,
                    p + ScreenOffset, new Vector2(3.0f, 1.4f), 31);
            }

            float keySize = phoneArt != null ? 32f * PhoneHeight / PhonePixelsHigh : 0.8f;
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = PlaceholderArt.Shape("Key " + KeyLabels[i], transform, PlaceholderArt.Circle,
                    phoneArt != null ? Color.clear : KeyColor, KeyPosition(i), new Vector2(keySize, keySize), 31);

                var button = keys[i].gameObject.AddComponent<PhoneKey>();
                button.Index = i;
                button.Digit = KeyLabels[i][0];
                button.Clicked += OnKeyClicked;
                keyButtons[i] = button;
            }
        }

        private Vector2 KeyPosition(int index)
        {
            int row = index / 3;
            int column = index % 3;
            if (phoneArt != null)
            {
                float k = PhoneHeight / PhonePixelsHigh; // world units per drawing pixel
                return PhoneCenter + new Vector2((KeyPixelX[column] - PhonePixelsWide * 0.5f) * k,
                    (PhonePixelsHigh * 0.5f - KeyPixelY[row]) * k);
            }
            return PhoneCenter + new Vector2((column - 1) * 0.95f, 0.85f - row * 0.95f);
        }

        private void OnGUI()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            float u = GuiDraw.UnitHeight;

            if (phoneArt != null)
            {
                // The drawing already shows the digits and what was dialled. Only "Calling 911..." is text.
                if (calling)
                {
                    Rect callRect = WorldRect(cam, PhoneCenter + new Vector2(0f, 0.4f), u * 0.1f, 2.6f);
                    GuiDraw.Label(callRect, "Calling 911...", GuiDraw.Small, GuiDraw.DarkText);
                }
                DrawSleepItOffButton(cam, u);
                return;
            }

            // Digits on the keypad.
            for (int i = 0; i < keys.Length; i++)
            {
                Rect keyRect = WorldRect(cam, KeyPosition(i), u * 0.08f);
                GuiDraw.Label(keyRect, KeyLabels[i], GuiDraw.Medium, GuiDraw.DarkText);
            }

            // What has been typed so far, on the phone screen.
            string display = calling ? "Calling 911..." : FormatTyped();
            Rect screenRect = WorldRect(cam, PhoneCenter + ScreenOffset, u * 0.12f, 2.6f);
            GuiDraw.Label(screenRect, display, calling ? GuiDraw.Small : GuiDraw.Medium, GuiDraw.DarkText);

            DrawSleepItOffButton(cam, u);
        }

        // The wrong choice on purpose: a common real mistake.
        private void DrawSleepItOffButton(Camera cam, float u)
        {
            // Plain "Choice" style (Figma 12) so it reads like a normal option, not a trap.
            const string label = "Let them sleep it off";
            Vector2 center = GuiDraw.WorldPoint(cam, FriendPosition + new Vector2(0f, 2.6f));
            float width = UiKit.ButtonWidth(label, UiKit.ButtonKind.Choice);
            float height = UiKit.ButtonHeight(UiKit.ButtonKind.Choice);
            var rect = new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);

            GUI.enabled = IsRunning;
            if (UiKit.Button(rect, label, UiKit.ButtonKind.Choice) && IsRunning)
            {
                wrongReason = "They can't sleep it off";
                Fail();
            }
            GUI.enabled = true;
        }

        private string FormatTyped()
        {
            string text = "";
            for (int i = 0; i < Number.Length; i++)
            {
                text += i < typed.Length ? typed[i].ToString() : "_";
                if (i < Number.Length - 1)
                {
                    text += " ";
                }
            }
            return text;
        }

        /// <summary>Screen rect centred on a world point, for IMGUI. widthWorld scales the box width in world units.</summary>
        private static Rect WorldRect(Camera cam, Vector2 world, float height, float widthWorld = 0.9f)
        {
            Vector3 center = cam.WorldToScreenPoint(world);
            Vector3 right = cam.WorldToScreenPoint(world + new Vector2(widthWorld * 0.5f, 0f));
            float width = Mathf.Abs(right.x - center.x) * 2f;
            return new Rect(center.x - width * 0.5f, Screen.height - center.y - height * 0.5f, width, height);
        }
    }
}
