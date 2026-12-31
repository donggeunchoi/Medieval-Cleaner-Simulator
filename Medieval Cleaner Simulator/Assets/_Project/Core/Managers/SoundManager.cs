using UnityEngine;

namespace Core.Managers
{
    // 로비와 의뢰 현장이 각자 소유한 소스를 사용한다. 씬이 바뀌면 재생도 함께 끝난다.
    public sealed class SoundManager : MonoBehaviour
    {
        private const string MasterKey = "Lobby.Master";
        private const string MusicKey = "Lobby.Music";
        private const string EffectsKey = "Lobby.Effects";
        private const float Percent = 100f;
        private const string FieldPath = "FieldMusic/Field";

        [SerializeField] private AudioSource music;
        [SerializeField] private AudioSource tap;
        [SerializeField] private WorkCycle cycle;
        [SerializeField] private AudioSource valuableFound;
        [SerializeField] private AudioSource questComplete;
        private double discoveryEndsAt;

        [SerializeField] private HomeEntrance homeEntrance;
        [SerializeField] private AudioClip homeMusic;

        // 플레이어 프리팹이 소유하며, 같은 프레임에 여러 얼룩을 닦아도 한 번만 재생한다.
        [System.Serializable]
        internal sealed class CleaningSounds
        {
            [SerializeField] private AudioSource source;
            [SerializeField] private AudioClip broom;
            [SerializeField] private AudioClip mop;
            [SerializeField] private AudioClip brush;
            [SerializeField] private AudioClip cloth;
            [SerializeField] private AudioClip glass;
            [SerializeField] private AudioClip wideBroom;
            [SerializeField] private AudioClip rake;
            [SerializeField] private AudioClip cleaner;
            [SerializeField] private AudioClip pickup;
            [SerializeField] private AudioClip wireBrush;
            [SerializeField] private AudioClip cleanCoat;
            [SerializeField] private AudioClip groomCoat;
            [SerializeField] private AudioClip pickHoof;

            private const float ReleaseSeconds = 0.09f;
            private int contactFrame = -1;
            private float gain;

            internal void Floor(ToolWheel.ETool _tool, bool _wide, bool _leaves)
            {
                switch (_tool)
                {
                    case ToolWheel.ETool.Broom:
                        Play(_leaves ? rake : _wide ? wideBroom : broom, !_leaves);
                        break;
                    case ToolWheel.ETool.Mop:
                        Play(mop);
                        break;
                    case ToolWheel.ETool.Brush:
                        Play(brush);
                        break;
                    case ToolWheel.ETool.Cloth:
                        Play(cloth);
                        break;
                }
            }

            internal void Window() => Play(glass);
            internal void Pickup() => Play(pickup, false);
            internal void Pour() => Play(cleaner, false);

            internal void Practice(EPracticeWork _work)
            {
                switch (_work)
                {
                    case EPracticeWork.Scrub:
                        Play(brush);
                        break;
                    case EPracticeWork.Wipe:
                        Play(cloth);
                        break;
                    case EPracticeWork.WireBrush:
                        Play(wireBrush);
                        break;
                    case EPracticeWork.CleanCoat:
                        Play(cleanCoat);
                        break;
                    case EPracticeWork.GroomCoat:
                        Play(groomCoat);
                        break;
                    case EPracticeWork.PickHoof:
                        Play(pickHoof);
                        break;
                }
            }

            private void Play(AudioClip _clip, bool _loop = true)
            {
                if (!source || !_clip || Time.timeScale <= 0f)
                {
                    return;
                }
                // 범위 청소에서는 즉시 끝나는 갈퀴 소리를 우선한다.
                if (contactFrame == Time.frameCount && (_loop || !source.loop))
                {
                    return;
                }
                contactFrame = Time.frameCount;
                // 보자기 수거(0.44초)가 수거음(0.54초)보다 빨라도 새 물건의 시작음을 들려준다.
                if (_clip == pickup && source.clip == pickup && source.isPlaying)
                {
                    source.PlayOneShot(pickup);
                    return;
                }
                if (source.clip != _clip || !source.isPlaying)
                {
                    source.Stop();
                    source.clip = _clip;
                    source.loop = _loop;
                    gain = SavedEffects / Percent;
                    source.volume = gain;
                    source.Play();
                }
                else
                {
                    source.volume = gain;
                }
            }

            internal void Release()
            {
                if (!source || !source.clip)
                {
                    return;
                }
                if (Time.timeScale <= 0f || !source.isPlaying)
                {
                    Stop();
                    return;
                }
                if (source.loop && Time.frameCount - contactFrame > 1)
                {
                    source.volume = Mathf.MoveTowards(source.volume, 0f, gain * Time.unscaledDeltaTime / ReleaseSeconds);
                    if (source.volume <= 0f)
                    {
                        Stop();
                    }
                }
            }

            internal void Stop()
            {
                contactFrame = -1;
                if (source)
                {
                    source.Stop();
                    source.clip = null;
                }
            }
        }

        [System.Serializable]
        internal sealed class Footsteps
        {
            [SerializeField] private AudioSource source;
            [SerializeField] private AudioClip[] walk;
            [SerializeField] private AudioClip[] run;

            private const float WalkStride = 1.27f;
            private const float RunStride = 1.68f;
            private const float CrouchStride = 0.9f;
            private const float FirstStep = 0.58f;
            private const float MinSpeed = 0.2f;
            private const float MinInterval = 0.27f;
            private float progress = FirstStep;
            private float nextStep;
            private int index;
            private bool left;

            internal void Move(float _speed, bool _running, bool _crouching)
            {
                if (_speed < MinSpeed || Time.deltaTime <= 0f)
                {
                    progress = FirstStep;
                    return;
                }

                // 실제 이동 거리로 보폭을 채운다. 걷기와 달리기를 전환해도 박자는 이어진다.
                float stride = _crouching ? CrouchStride : _running ? RunStride : WalkStride;
                progress += _speed * Time.deltaTime / stride;
                if (progress < 1f || Time.time < nextStep)
                {
                    return;
                }
                progress %= 1f;
                nextStep = Time.time + MinInterval;
                AudioClip[] clips = _running ? run : walk;
                if (!source || clips == null || clips.Length == 0)
                {
                    return;
                }
                index %= clips.Length;
                AudioClip clip = clips[index++];
                if (!clip)
                {
                    return;
                }
                float gain = _crouching ? 0.16f : _running ? 0.35f : 0.30f;
                source.volume = SavedEffects / Percent * gain;
                source.pitch = left ? 0.985f : 1.015f;
                left = !left;
                source.clip = clip;
                source.Play();
            }

            internal void Stop()
            {
                progress = FirstStep;
                nextStep = 0f;
                if (source)
                {
                    source.Stop();
                }
            }
        }

        internal static int SavedMaster => PlayerPrefs.GetInt(MasterKey, 80);
        internal static int SavedMusic => PlayerPrefs.GetInt(MusicKey, 55);
        internal static int SavedEffects => PlayerPrefs.GetInt(EffectsKey, 75);
        internal static float MasterPercent => AudioListener.volume * Percent;

        private void OnEnable()
        {
            if (cycle)
            {
                ApplyVolume(SavedMaster, SavedMusic, SavedEffects);
                cycle.PlayerMoved += OnPlayerMoved;
                cycle.ValuableFound += OnValuableFound;
                cycle.QuestCompleted += OnQuestCompleted;
                if (homeEntrance)
                {
                    // 첫 청소를 마칠 때까지 집 HUD가 꺼져 있어도 기상 연출부터 재생한다.
                    homeEntrance.PlaceChanged += OnPlaceChanged;
                    OnPlaceChanged(homeEntrance.Place);
                }
            }
        }

        private void OnDisable()
        {
            if (cycle)
            {
                cycle.PlayerMoved -= OnPlayerMoved;
                cycle.ValuableFound -= OnValuableFound;
                cycle.QuestCompleted -= OnQuestCompleted;
                StopQuestSounds();
                if (homeEntrance)
                {
                    homeEntrance.PlaceChanged -= OnPlaceChanged;
                }
                PlayMusic(null);
            }
        }

        internal static void SetMaster(float _value)
        {
            AudioListener.volume = _value / Percent;
            PlayerPrefs.SetInt(MasterKey, Mathf.RoundToInt(_value));
        }

        internal void ApplyVolume(float _master, float _music, float _effects)
        {
            AudioListener.volume = _master / Percent;
            music.volume = _music / Percent;
            if (tap)
            {
                tap.volume = _effects / Percent;
            }
        }

        internal static void SaveVolume(int _master, int _music, int _effects)
        {
            PlayerPrefs.SetInt(MasterKey, _master);
            PlayerPrefs.SetInt(MusicKey, _music);
            PlayerPrefs.SetInt(EffectsKey, _effects);
        }

        internal void PlayLobby()
        {
            music.Play();
        }

        internal static void PlayUiEffect(AudioSource _source)
        {
            if (!_source || !_source.clip)
            {
                return;
            }
            _source.volume = SavedEffects / Percent;
            _source.Play();
        }

        internal void PlayTap()
        {
            tap.Play();
        }

        private void OnValuableFound()
        {
            if (!valuableFound || !valuableFound.clip)
            {
                return;
            }
            valuableFound.volume = SavedEffects / Percent;
            valuableFound.Play();
            discoveryEndsAt = AudioSettings.dspTime + valuableFound.clip.length;
        }

        private void OnQuestCompleted()
        {
            if (!questComplete || !questComplete.clip)
            {
                return;
            }
            // 마지막 오염에서 귀중품이 드러나면 발견음이 끝난 다음 완료음을 울린다.
            questComplete.volume = SavedEffects / Percent;
            double delay = discoveryEndsAt - AudioSettings.dspTime;
            if (delay > 0)
            {
                questComplete.PlayDelayed((float)delay);
            }
            else
            {
                questComplete.Play();
            }
        }

        private void StopQuestSounds()
        {
            discoveryEndsAt = 0;
            if (valuableFound)
            {
                valuableFound.Stop();
            }
            if (questComplete)
            {
                questComplete.Stop();
            }
        }

        private void OnPlayerMoved(bool _toField)
        {
            StopQuestSounds();
            // 의뢰 번호의 앞자리 0을 보존한다. 집이 없는 공용 검증 씬은 복귀 시 무음이다.
            PlayMusic(_toField ? Resources.Load<AudioClip>(FieldPath + QuestField.MapOf(QuestManager.Instance.Current.Id)) : homeMusic);
        }

        private void OnPlaceChanged(EPlace _place)
        {
            PlayMusic(_place == EPlace.Home ? homeMusic : null);
        }

        private void PlayMusic(AudioClip _clip)
        {
            if (music.clip == _clip)
            {
                return;
            }
            music.Stop();
            music.clip = _clip;
            if (_clip)
            {
                music.Play();
            }
        }
    }
}
