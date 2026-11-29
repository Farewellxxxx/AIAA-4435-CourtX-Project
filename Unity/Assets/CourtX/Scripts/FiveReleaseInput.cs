#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX) && !COURTX_QUEST
using System;
using UnityEngine;

namespace CourtX
{
    internal sealed class FiveReleaseInput
    {
#if COURTX_FIVE_REVIEW
        internal const string Preference = "CourtX.QA.ReleaseKey";
#else
        internal const string Preference = "CourtX.ReleaseKey";
#endif
        internal static readonly (KeyCode key, string label)[] Options =
        {
            (KeyCode.Q, "Q"), (KeyCode.E, "E"), (KeyCode.Return, "回车"), (KeyCode.Mouse0, "鼠标左键")
        };
        int selected;
        int entryFrame = -1;
        bool waitingForRelease;
        internal KeyCode Key => Options[selected].key;
        internal string Label => Options[selected].label;

        internal void Load()
        {
            var saved = (KeyCode)PlayerPrefs.GetInt(Preference, (int)KeyCode.Q);
            selected = Mathf.Max(0, Array.FindIndex(Options, option => option.key == saved));
        }

        internal void Select(int index)
        {
            if (index == selected) return;
            selected = index;
            PlayerPrefs.SetInt(Preference, (int)Key);
            PlayerPrefs.Save();
        }

        internal bool Read(Func<KeyCode, bool> readKey) =>
            readKey(Key) || (Key == KeyCode.Return && readKey(KeyCode.KeypadEnter));

        internal void EnterCourt(int frame, bool held)
        {
            entryFrame = frame;
            waitingForRelease = held;
        }

        internal bool PressedOnCourt(int frame, bool held, bool down)
        {
            if (frame == entryFrame) return false;
            if (waitingForRelease)
            {
                waitingForRelease = held;
                return false;
            }
            return down;
        }
    }
}
#endif
