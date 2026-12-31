using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

internal enum GameAction
{
    Forward, Back, Left, Right, Run, Crouch, Interact, Inventory,
    Use, Wheel, Page, Plant, ReturnGoods, CloseLetter, Skip
}

internal static class GameControls
{
    private const string Preference = "Player.Controls.v1";
    private const int MouseLeft = -1;
    private const int MouseRight = -2;
    private const int MouseMiddle = -3;
    private const int MouseBack = -4;
    private const int MouseForward = -5;

    private static readonly int[] defaults =
    {
        (int)Key.W, (int)Key.S, (int)Key.A, (int)Key.D, (int)Key.LeftShift, (int)Key.C, (int)Key.E, (int)Key.I,
        MouseLeft, MouseRight, (int)Key.R, (int)Key.F, (int)Key.G, (int)Key.Q, (int)Key.Space
    };

    internal static event Action Changed;
    private static int[] active;
    private static int[] Active => active ??= Decode(PlayerPrefs.GetString(Preference, ""));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reload()
    {
        active = null;
        labels = null;
    }

    internal static int[] Copy(bool _defaults = false)
    {
        return (int[])(_defaults ? defaults : Active).Clone();
    }

    // 음수는 마우스, 양수는 Input System의 Key 값이다. 좌우 보조키는 한 쌍으로 취급한다.
    private static int Normalize(Key _key)
    {
        return (int)(_key switch
        {
            Key.RightShift => Key.LeftShift,
            Key.RightCtrl => Key.LeftCtrl,
            Key.RightAlt => Key.LeftAlt,
            _ => _key
        });
    }

    private static bool Allowed(int _code)
    {
        if (_code < 0)
        {
            return _code >= MouseForward;
        }
        Key key = (Key)_code;
        return _code > 0 && _code <= (int)Key.F12 && key != Key.Escape &&
               key != Key.LeftMeta && key != Key.RightMeta && key != Key.ContextMenu &&
               key != Key.CapsLock && key != Key.NumLock && key != Key.ScrollLock &&
               key != Key.PrintScreen && key != Key.Pause &&
               _code == Normalize(key) && Enum.IsDefined(typeof(Key), key);
    }

    internal static int[] Decode(string _value)
    {
        string[] parts = _value.Split(',');
        if (parts.Length != defaults.Length)
        {
            return Copy(true);
        }
        int[] keys = new int[parts.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            if (!int.TryParse(parts[i], out keys[i]) || !Allowed(keys[i]) || Array.IndexOf(keys, keys[i], 0, i) >= 0)
            {
                return Copy(true);
            }
        }
        return keys;
    }

    internal static void Apply(int[] _keys)
    {
        string value = string.Join(",", _keys);
        active = Decode(value);
        PlayerPrefs.SetString(Preference, string.Join(",", active));
        PlayerPrefs.Save();
        labels = null;
        Changed?.Invoke();
    }

    internal static void Assign(int[] _draft, int _index, int _code)
    {
        int other = Array.IndexOf(_draft, _code);
        if (other >= 0)
        {
            _draft[other] = _draft[_index];
        }
        _draft[_index] = _code;
    }

    private static ButtonControl Control(int _code)
    {
        var mouse = Mouse.current;
        var keyboard = Keyboard.current;
        return _code switch
        {
            MouseLeft => mouse?.leftButton,
            MouseRight => mouse?.rightButton,
            MouseMiddle => mouse?.middleButton,
            MouseBack => mouse?.backButton,
            MouseForward => mouse?.forwardButton,
            (int)Key.LeftShift => keyboard?.shiftKey,
            (int)Key.LeftCtrl => keyboard?.ctrlKey,
            (int)Key.LeftAlt => keyboard?.altKey,
            _ => keyboard?[(Key)_code]
        };
    }

    // 팝업에서 좌클릭과 기본 제출 키는 선택한 UI 버튼만 조작한다.
    internal static bool AllowsMenuShortcut(GameAction _action)
    {
        int code = Active[(int)_action];
        return code != MouseLeft && code != (int)Key.Enter && code != (int)Key.NumpadEnter &&
               code != (int)Key.Space;
    }

    internal static bool Down(GameAction _action) => Control(Active[(int)_action])?.wasPressedThisFrame == true;
    internal static bool Held(GameAction _action) => Control(Active[(int)_action])?.isPressed == true;

    internal static int Capture()
    {
        if (Keyboard.current != null)
        {
            foreach (KeyControl key in Keyboard.current.allKeys)
            {
                if (key.wasPressedThisFrame)
                {
                    int code = Normalize(key.keyCode);
                    return Allowed(code) ? code : 0;
                }
            }
        }
        for (int code = MouseLeft; code >= MouseForward; code--)
        {
            if (Control(code)?.wasPressedThisFrame == true)
            {
                return code;
            }
        }
        return 0;
    }

    private static string[] labels;

    internal static string Label(GameAction _action)
    {
        labels ??= Array.ConvertAll(Active, Name);
        return labels[(int)_action];
    }

    // 프리팹에 저장된 실습 안내는 바뀐 마우스 키를 한 번만 치환한다.
    internal static string Hint(string _text)
    {
        if (string.IsNullOrEmpty(_text))
        {
            return _text;
        }
        return _text.Replace("좌클릭", "{USE}").Replace("우클릭", "{WHEEL}")
            .Replace("{USE}", Label(GameAction.Use)).Replace("{WHEEL}", Label(GameAction.Wheel))
            .Replace("[E]", "[" + Label(GameAction.Interact) + "]");
    }

    internal static string Name(int _code)
    {
        return _code switch
        {
            MouseLeft => "좌클릭",
            MouseRight => "우클릭",
            MouseMiddle => "휠 클릭",
            MouseBack => "마우스 4",
            MouseForward => "마우스 5",
            (int)Key.LeftShift => "Shift",
            (int)Key.LeftCtrl => "Ctrl",
            (int)Key.LeftAlt => "Alt",
            (int)Key.UpArrow => "위 화살표",
            (int)Key.DownArrow => "아래 화살표",
            (int)Key.LeftArrow => "왼쪽 화살표",
            (int)Key.RightArrow => "오른쪽 화살표",
            _ => ((Key)_code).ToString().Replace("Digit", "")
        };
    }
}
