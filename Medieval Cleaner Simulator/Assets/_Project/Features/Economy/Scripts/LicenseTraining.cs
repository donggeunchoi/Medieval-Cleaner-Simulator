using System;
using System.Linq;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 라이선스 실습을 진행하고 마친 단계를 기록한다. 실습 장소를 나가면 중단되고, 마친 단계는 남아 이어할 수 있다.
public sealed class LicenseTraining : MonoBehaviour
{
    [SerializeField] private PlayerHands hands;
    [SerializeField] private PracticeTools tools;
    // 상점 실내나 실습장에 꺼 둔 실습 원본. 준비된 라이선스마다 하나씩 연결한다
    [SerializeField] private TrainingCourse[] courses;
    [SerializeField] private GameObject panel;
    [SerializeField] private Text heading;
    [SerializeField] private Text progress;
    [SerializeField] private Text hint;
    [SerializeField] private HeatGauge gauge;
    [SerializeField, Min(0f)] private float resultSeconds = 5f;
    [SerializeField, Min(0f)] private float warningSeconds = 4f;

    // 단계가 이보다 많으면 진행도를 좁게 붙인다
    private const int WideSteps = 5;
    private readonly SerialDisposable hideTimer = new SerialDisposable();
    private UserManager user;
    private TrainingCourse course;
    private bool retraining;
    private bool finished;
    private string warning;
    private float warnedUntil;

    internal string ActiveId => Running ? course.LicenseId : null;
    public bool Running => course != null;

    private void Start()
    {
        user = UserManager.Instance;
        // 새 게임을 시작하면 진행 중인 실습도 버린다
        user.GameReset.Subscribe(_ => Stop()).AddTo(this);
    }

    private void Update()
    {
        if (Running && !course.transform.parent.gameObject.activeInHierarchy)
        {
            Stop();
        }
        // 청소 처리가 끝나기 전에 손과 보자기를 비우지 않도록 다음 프레임에 마친다
        if (finished)
        {
            Finish();
        }
        if (Running)
        {
            ShowHint();
        }
    }

    private void OnDestroy()
    {
        hideTimer.Dispose();
    }

    public EPlace PlaceOf(string _licenseId)
    {
        return Source(_licenseId).Place;
    }

    private TrainingCourse Source(string _licenseId)
    {
        return courses.First(_course => _course.LicenseId == _licenseId);
    }

    public void Begin(string _licenseId)
    {
        Stop();
        TrainingCourse source = Source(_licenseId);
        course = Instantiate(source, source.transform.parent);
        // 재교육은 처음부터 다시 하고, 자격과 기록은 그대로 둔다
        retraining = user.HasLicense(_licenseId);
        course.Begin(_step => !retraining && user.IsStepTrained(_licenseId, _step));
        course.ProgressChanged += OnProgress;
        course.Mistaken += OnMistaken;
        tools.Begin(course.PracticeTargets);
        heading.text = EconomyCatalog.Licenses[_licenseId].Name + (retraining ? " 재교육" : " 실습");
        hideTimer.Disposable = Disposable.Empty;
        panel.SetActive(true);
        ShowProgress();
    }

    private void OnMistaken(string _reason)
    {
        warning = _reason;
        warnedUntil = Time.time + warningSeconds;
    }

    private void OnProgress()
    {
        string licenseId = course.LicenseId;
        int done = 0;
        for (int step = 0; step < course.StepCount; step++)
        {
            if (course.IsDone(step))
            {
                done++;
                user.RecordTraining(licenseId, step, course.Control(step));
            }
        }
        ShowProgress();
        finished = done == course.StepCount;
    }

    private void ShowProgress()
    {
        gauge.Follow(course.ShownHeat);
        progress.text = string.Join(course.StepCount > WideSteps ? "  " : "     ", Enumerable.Range(0, course.StepCount).Select(course.Label));
    }

    // 조준한 대상의 안내가 먼저다. 없으면 아직 마치지 않은 단계 가운데 처음 쓰는 조작을 안내한다.
    private void ShowHint()
    {
        string text = Time.time < warnedUntil ? warning : tools.Message;
        if (text == "")
        {
            for (int step = 0; step < course.StepCount; step++)
            {
                if (!course.IsDone(step) && !user.KnowsControl(course.Control(step)))
                {
                    text = course.Hint(step);
                    break;
                }
            }
        }
        hint.text = text;
    }

    private void Finish()
    {
        string result = retraining ? "모든 단계를 다시 마쳤습니다" : EconomyCatalog.Licenses[course.LicenseId].Name + " 자격을 얻었습니다";
        Discard();
        heading.text = "실습 완료";
        progress.text = result;
        hint.text = "";
        hideTimer.Disposable = Observable.Timer(TimeSpan.FromSeconds(resultSeconds)).Subscribe(_ => panel.SetActive(false));
    }

    private void Stop()
    {
        if (!Running)
        {
            return;
        }
        Discard();
        panel.SetActive(false);
    }

    private void Discard()
    {
        course.ProgressChanged -= OnProgress;
        course.Mistaken -= OnMistaken;
        warnedUntil = 0f;
        tools.End();
        gauge.Follow(null);
        // 손에 든 실습 쓰레기와 보자기를 비운다
        hands.EmptyHands();
        course.Discard();
        course = null;
        finished = false;
    }
}
