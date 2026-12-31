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
        [SerializeField] private Button newGameButton;
        [SerializeField] private GameObject saveDialog;
        [SerializeField] private Text saveMessage;
        [SerializeField] private Button dismissButton;
        [SerializeField] private Button createButton;
        [SerializeField] private Text newGameLabel;
        [SerializeField] private Text dismissLabel;
        [SerializeField] private Text createLabel;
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

        internal const string MasterKey = "Lobby.Master";
        private const string MusicKey = "Lobby.Music";
        private const string EffectsKey = "Lobby.Effects";
        private const string LanguageKey = "Lobby.Language";
        private const int DefaultMaster = 80;
        private const int DefaultMusic = 55;
        private const int DefaultEffects = 75;
        private const float Percent = 100f;
        private int language;
        private bool loading;
        private static readonly string[] LoadingLabels = { "불러오는 중", "Loading", "加载中", "読み込み中", "กำลังโหลด" };

        // Start, settings, quit, master, music, effects, language, close, language name, credits, back.
        private static readonly string[][] Translations =
        {
            new[] { "이어하기", "설정", "게임 종료", "전체 음량", "배경음", "효과음", "로비 언어", "닫기", "한국어", "크레딧", "뒤로" },
            new[] { "Continue", "Settings", "Quit Game", "Master volume", "Music", "Effects", "Lobby language", "Close", "English", "Credits", "Back" },
            new[] { "继续游戏", "设置", "退出游戏", "总音量", "背景音乐", "音效", "大厅语言", "关闭", "简体中文", "版权信息", "返回" },
            new[] { "つづきから", "設定", "ゲーム終了", "全体音量", "音楽", "効果音", "ロビー言語", "閉じる", "日本語", "クレジット", "戻る" },
            new[] { "เล่นต่อ", "ตั้งค่า", "ออกจากเกม", "ระดับเสียงรวม", "ดนตรี", "เสียงเอฟเฟกต์", "ภาษาเมนู", "ปิด", "ไทย", "เครดิต", "กลับ" },
        };

        private static readonly string[][] SaveLabels =
        {
            new[] { "새로하기", "나가기", "저장된 데이터가 없습니다.", "기존 진행 상황을 덮어쓰고 새로 시작할까요?", "저장 실패 · 다시 시도해 주세요." },
            new[] { "New Game", "Back", "No saved game found.", "Overwrite your progress and start a new game?", "Save failed. Please retry." },
            new[] { "新游戏", "返回", "没有存档。", "要覆盖现有存档并开始新游戏吗？", "保存失败，请重试。" },
            new[] { "はじめから", "戻る", "セーブデータがありません。", "セーブデータを上書きして始めますか？", "保存できませんでした。もう一度お試しください。" },
            new[] { "เกมใหม่", "กลับ", "ไม่พบข้อมูลบันทึก", "เขียนทับข้อมูลเดิมและเริ่มเกมใหม่หรือไม่", "บันทึกไม่สำเร็จ กรุณาลองใหม่" }
        };

        private void Awake()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            master.SetValueWithoutNotify(PlayerPrefs.GetInt(MasterKey, DefaultMaster));
            music.SetValueWithoutNotify(PlayerPrefs.GetInt(MusicKey, DefaultMusic));
            effects.SetValueWithoutNotify(PlayerPrefs.GetInt(EffectsKey, DefaultEffects));
            ApplyVolume();
            ApplyLanguage(Mathf.Clamp(PlayerPrefs.GetInt(LanguageKey, 0), 0, Translations.Length - 1));

            startButton.onClick.AddListener(() => ChooseGame(false));
            newGameButton.onClick.AddListener(() => ChooseGame(true));
            dismissButton.onClick.AddListener(DismissSaveDialog);
            createButton.onClick.AddListener(CreateGame);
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
            if (UserManager.Instance.ProgressFile is { HasProgress: false, Blocked: false })
            {
                ChooseGame(false);
            }
        }

        private void RefreshSaveNotice()
        {
            UserProgressFile file = UserManager.Instance?.ProgressFile;
            if (file == null)
            {
                return;
            }
            newGameButton.interactable = !file.Blocked;
            startButton.interactable = !file.Blocked;
            if (file.Notice != null)
            {
                labels[0].text = file.Notice;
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
            if (saveDialog.activeSelf)
            {
                DismissSaveDialog();
            }
            else if (creditsPanel.activeInHierarchy)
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

            newGameLabel.font = createLabel.font = dismissLabel.font = saveMessage.font = fonts[language];
            newGameLabel.text = createLabel.text = SaveLabels[language][0];
            dismissLabel.text = SaveLabels[language][1];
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

#if UNITY_EDITOR
        public string ResetGameDataForEditor()
        {
            UserProgressFile file = UserManager.Instance?.ProgressFile;
            if (loading || file == null || file.Blocked || file.NeedsReset || StoreManager.Instance == null)
            {
                return "로비에서 저장을 열 수 있는 상태인지 확인하세요.";
            }
            try
            {
                StoreManager.Instance.StartNewGame();
            }
            catch (System.Exception error) when (error is System.IO.IOException || error is System.UnauthorizedAccessException || error is System.IO.InvalidDataException || error is System.OverflowException || error is System.InvalidOperationException || error is System.ArgumentException)
            {
                return "게임 진행 초기화에 실패했습니다. Console과 저장 상태를 확인하세요.";
            }
            master.SetValueWithoutNotify(DefaultMaster);
            music.SetValueWithoutNotify(DefaultMusic);
            effects.SetValueWithoutNotify(DefaultEffects);
            ApplyVolume();
            ApplyLanguage(0);
            SaveSettings();
            if (saveDialog.activeSelf)
            {
                DismissSaveDialog();
            }
            RefreshSaveNotice();
            return null;
        }
#endif

        private void ChooseGame(bool _newGame)
        {
            UserProgressFile file = UserManager.Instance.ProgressFile;
            if (loading || settingsPopup.activeSelf || saveDialog.activeSelf || file == null || file.Blocked)
            {
                return;
            }
            if (!_newGame && file.HasProgress && !UserManager.Instance.SavePending)
            {
                StartGame();
                return;
            }
            menu.interactable = false;
            menu.blocksRaycasts = false;
            saveDialog.SetActive(true);
            saveMessage.text = file.NeedsReset ? file.Notice : SaveLabels[language][file.HasProgress ? 3 : 2];
            dismissButton.Select();
            if (_newGame && !file.HasProgress && !file.NeedsReset)
            {
                CreateGame();
            }
        }

        private void DismissSaveDialog()
        {
            saveDialog.SetActive(false);
            menu.interactable = true;
            menu.blocksRaycasts = true;
            startButton.Select();
        }

        private void CreateGame()
        {
            UserProgressFile file = UserManager.Instance.ProgressFile;
            if (!saveDialog.activeSelf || loading || file.Blocked)
            {
                return;
            }
            try
            {
                file.ConfirmReset();
                StoreManager.Instance.StartNewGame();
                if (UserManager.Instance.SavePending || !file.HasProgress)
                {
                    saveMessage.text = SaveLabels[language][4];
                    return;
                }
            }
            catch (System.Exception error) when (error is System.IO.IOException || error is System.UnauthorizedAccessException || error is System.IO.InvalidDataException || error is System.OverflowException || error is System.InvalidOperationException || error is System.ArgumentException)
            {
                saveMessage.text = SaveLabels[language][4];
                return;
            }
            DismissSaveDialog();
            StartGame();
        }

        private void StartGame()
        {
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

            ExitGame();
        }

        internal static void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
