using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Core.Managers
{
    public sealed class LobbyUIManagers : MonoBehaviour
    {
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject settingsPopup;
        [SerializeField] private CanvasGroup menu;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button previousLanguage;
        [SerializeField] private Button nextLanguage;
        [SerializeField] private Slider master;
        [SerializeField] private Slider music;
        [SerializeField] private Slider effects;
        [SerializeField] private Text masterValue;
        [SerializeField] private Text musicValue;
        [SerializeField] private Text effectsValue;
        [SerializeField] private AudioSource soundtrack;
        [SerializeField] private AudioSource tap;
        [SerializeField] private Font[] fonts;
        [SerializeField] private Font titleFont;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button previousCredit;
        [SerializeField] private Button nextCredit;
        [SerializeField] private Text creditsHeading;
        [SerializeField] private Text creditName;
        [SerializeField] private Text creditBody;
        [SerializeField] private ScrollRect creditScroll;
        [SerializeField] private Credit[] credits;

        [System.Serializable]
        private struct Credit
        {
            public string asset;
            public TextAsset notice;
        }

        private int creditIndex;
        [SerializeField] private Text popupHeading;
        [SerializeField] private Text[] labels;

        private const string MasterKey = "Lobby.Master";
        private const string MusicKey = "Lobby.Music";
        private const string EffectsKey = "Lobby.Effects";
        private const string LanguageKey = "Lobby.Language";
        private const float Percent = 100f;
        private int language;
        private bool loading;
        private static readonly string[] LoadingLabels = { "불러오는 중", "Loading", "加载中", "読み込み中", "กำลังโหลด" };

        // Start, settings, quit, master, music, effects, language, close, language name, credits, back.
        private static readonly string[][] Translations =
        {
            new[] { "게임 시작", "설정", "게임 종료", "전체 음량", "배경음", "효과음", "언어", "닫기", "한국어", "크레딧", "뒤로" },
            new[] { "Start Game", "Settings", "Quit Game", "Master volume", "Music", "Effects", "Language", "Close", "English", "Credits", "Back" },
            new[] { "开始游戏", "设置", "退出游戏", "总音量", "背景音乐", "音效", "语言", "关闭", "简体中文", "版权信息", "返回" },
            new[] { "ゲーム開始", "設定", "ゲーム終了", "全体音量", "音楽", "効果音", "言語", "閉じる", "日本語", "クレジット", "戻る" },
            new[] { "เริ่มเกม", "ตั้งค่า", "ออกจากเกม", "ระดับเสียงรวม", "ดนตรี", "เสียงเอฟเฟกต์", "ภาษา", "ปิด", "ไทย", "เครดิต", "กลับ" },
        };

        private void Awake()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            master.SetValueWithoutNotify(PlayerPrefs.GetInt(MasterKey, 80));
            music.SetValueWithoutNotify(PlayerPrefs.GetInt(MusicKey, 55));
            effects.SetValueWithoutNotify(PlayerPrefs.GetInt(EffectsKey, 75));
            ApplyVolume();
            ApplyLanguage(Mathf.Clamp(PlayerPrefs.GetInt(LanguageKey, 0), 0, Translations.Length - 1));

            startButton.onClick.AddListener(StartGame);
            settingsButton.onClick.AddListener(() => ShowSettings(true));
            closeButton.onClick.AddListener(() => ShowSettings(false));
            quitButton.onClick.AddListener(QuitGame);
            previousLanguage.onClick.AddListener(() => ChangeLanguage(-1));
            nextLanguage.onClick.AddListener(() => ChangeLanguage(1));
            creditsButton.onClick.AddListener(() => ShowCredits(true));
            backButton.onClick.AddListener(() => ShowCredits(false));
            previousCredit.onClick.AddListener(() => ReadCredit(creditIndex - 1));
            nextCredit.onClick.AddListener(() => ReadCredit(creditIndex + 1));
            master.onValueChanged.AddListener(_ => ApplyVolume());
            music.onValueChanged.AddListener(_ => ApplyVolume());
            effects.onValueChanged.AddListener(_ => ApplyVolume());
            soundtrack.Play();
        }

        // 모든 매니저의 Awake(기본 지급품과 의뢰 카탈로그 초기화)가 끝난 뒤 한 번만 복원한다.
        private void Start()
        {
            string directory = Application.persistentDataPath;
#if UNITY_EDITOR
            directory = UnityEditor.SessionState.GetString("MedievalCleaner.TestSaveDirectory", directory);
#endif
            UserManager.Instance.OpenProgress(directory, QuestManager.Instance.Letters);
            RefreshSaveNotice();
        }

        private bool resetConfirmed;

        private void RefreshSaveNotice()
        {
            UserProgressFile file = UserManager.Instance?.ProgressFile;
            if (file?.Notice != null)
            {
                labels[0].text = file.Notice;
                startButton.interactable = !file.Blocked;
            }
        }

        private readonly InputAction cancel = new InputAction(binding: "<Keyboard>/escape");

        private void OnEnable()
        {
            cancel.performed += ClosePopup;
            cancel.Enable();
        }

        private void OnDisable()
        {
            cancel.Disable();
            cancel.performed -= ClosePopup;
            if (settingsPopup.activeSelf)
            {
                SaveSettings();
            }
        }

        private void OnDestroy()
        {
            cancel.Dispose();
        }

        private void ClosePopup(InputAction.CallbackContext _context)
        {
            if (creditsPanel.activeInHierarchy)
            {
                ShowCredits(false);
            }
            else if (settingsPopup.activeSelf)
            {
                ShowSettings(false);
            }
        }

        private void ShowSettings(bool _open)
        {
            menu.alpha = _open ? 0f : 1f;
            menu.interactable = !_open;
            menu.blocksRaycasts = !_open;
            settingsPopup.SetActive(_open);
            if (_open)
            {
                master.Select();
            }
            else
            {
                SaveSettings();
                settingsButton.Select();
            }
            tap.Play();
        }

        private void ShowCredits(bool _open)
        {
            settingsPanel.SetActive(!_open);
            creditsPanel.SetActive(_open);
            if (_open)
            {
                ReadCredit(0);
                backButton.Select();
            }
            else
            {
                creditsButton.Select();
                tap.Play();
            }
        }

        private void ReadCredit(int _index)
        {
            creditIndex = (_index + credits.Length) % credits.Length;
            Credit entry = credits[creditIndex];
            creditName.text = $"{entry.asset}    {creditIndex + 1} / {credits.Length}";
            creditBody.text = entry.notice.text;
            creditScroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            creditScroll.verticalNormalizedPosition = 1f;
            tap.Play();
        }

        private void ApplyVolume()
        {
            AudioListener.volume = master.value / Percent;
            soundtrack.volume = music.value / Percent;
            tap.volume = effects.value / Percent;
            masterValue.text = $"{master.value:0}%";
            musicValue.text = $"{music.value:0}%";
            effectsValue.text = $"{effects.value:0}%";
        }

        private void ChangeLanguage(int _step)
        {
            ApplyLanguage((language + _step + Translations.Length) % Translations.Length);
            tap.Play();
        }

        private void ApplyLanguage(int _index)
        {
            language = _index;
            string[] words = Translations[language];
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].font = fonts[language];
                labels[i].text = words[i];
            }

            popupHeading.font = language < 2 ? titleFont : fonts[language];
            popupHeading.text = words[1];
            creditsHeading.font = popupHeading.font;
            creditsHeading.text = words[9];
            RefreshSaveNotice();
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetInt(MasterKey, (int)master.value);
            PlayerPrefs.SetInt(MusicKey, (int)music.value);
            PlayerPrefs.SetInt(EffectsKey, (int)effects.value);
            PlayerPrefs.SetInt(LanguageKey, language);
            PlayerPrefs.Save();
        }

        private void StartGame()
        {
            if (loading || settingsPopup.activeSelf)
            {
                return;
            }

            UserProgressFile file = UserManager.Instance.ProgressFile;
            if (file == null || file.Blocked)
            {
                return;
            }
            if (file.NeedsReset)
            {
                if (!resetConfirmed)
                {
                    resetConfirmed = true;
                    labels[0].text = "다시 눌러 새 게임 확인";
                    return;
                }
                try
                {
                    file.ConfirmReset();
                    StoreManager.Instance.StartNewGame();
                }
                catch (System.Exception error) when (error is System.IO.IOException || error is System.UnauthorizedAccessException)
                {
                    labels[0].text = "새 게임 준비 실패 · " + error.Message;
                    return;
                }
            }
            loading = true;
            menu.interactable = false;
            tap.Play();
            labels[0].text = LoadingLabels[language] + " 0%";
            // 로비에서 먼저 한 프레임을 그린 뒤 실제 로드 요청을 보낸다.
            Observable.NextFrame().Subscribe(_ =>
            {
                var operation = SceneManager.LoadSceneAsync("Main");
                int last = 0;
                Observable.EveryUpdate().TakeWhile(_frame => !operation.isDone).Subscribe(_frame =>
                {
                    int percent = Mathf.FloorToInt(operation.progress * 100f);
                    if (last != percent)
                    {
                        last = percent;
                        labels[0].text = $"{LoadingLabels[language]} {percent}%";
                    }
                }).AddTo(this);
            }).AddTo(this);
        }

        private void QuitGame()
        {
            if (settingsPopup.activeSelf || loading)
            {
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}