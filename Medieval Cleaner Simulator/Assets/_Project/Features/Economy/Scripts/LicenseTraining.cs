using System.Linq;
using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 라이선스 실습을 진행하고 마친 단계를 기록한다. 실습 장소를 나가면 중단되고, 마친 단계는 남아 이어할 수 있다.
// 모두 마치면 결과물을 남겨 두고, 그 자리에서 처음부터 다시 할 수 있다.
public sealed class LicenseTraining : MonoBehaviour
{
    [SerializeField] private PlayerHands hands;
    [SerializeField] private PracticeTools tools;
    [SerializeField] private TimingGauge gauge;
    // 상점 실내나 실습장에 꺼 둔 실습 원본. 준비된 라이선스마다 하나씩 연결한다
    [SerializeField] private TrainingCourse[] courses;
    [SerializeField] private GameObject panel;
    [SerializeField] private Text heading;
    [SerializeField] private Text progress;
    [SerializeField] private Text hint;

    // 단계가 이보다 많으면 진행도를 좁게 붙인다
    private const int WideSteps = 5;
    private UserManager user;
    private TrainingCourse course;
    private bool retraining;
    private bool finished;
    // 모두 마쳐 결과물만 보여 주는 상태
    private bool completed;

    // 마친 뒤 결과물을 보여 주는 동안에도 전시물 대신 실습 배치가 남아 있다
    internal string ActiveId => course != null ? course.LicenseId : null;
    public bool Running => course != null && !completed;

    private void Start()
    {
        user = UserManager.Instance;
        // 새 게임을 시작하면 진행 중인 실습도 버린다
        user.GameReset.Subscribe(_ => Stop()).AddTo(this);
    }

    private void Update()
    {
        if (course != null && !course.transform.parent.gameObject.activeInHierarchy)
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
        else if (completed && hands.IsFree && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Begin(course.LicenseId);
        }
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
        tools.Begin(course.PracticeTargets);
        heading.text = EconomyCatalog.Licenses[_licenseId].Name + (retraining ? " 재교육" : " 실습");
        panel.SetActive(true);
        ShowProgress();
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
        progress.text = string.Join(course.StepCount > WideSteps ? "  " : "     ", Enumerable.Range(0, course.StepCount).Select(course.Label));
    }

    // 조준한 대상의 안내가 먼저다. 없으면 아직 마치지 않은 단계 가운데 처음 쓰는 조작을 안내한다.
    private void ShowHint()
    {
        string text = GameControls.Hint(tools.Message);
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
        gauge.Show(tools.Beat, tools.BeatZone, tools.PerfectZone);
    }

    private void Finish()
    {
        string result = retraining ? "모든 단계를 다시 마쳤습니다" : EconomyCatalog.Licenses[course.LicenseId].Name + " 자격을 얻었습니다";
        Close();
        // 고친 마차나 다듬은 정원은 다시 하거나 나갈 때까지 남긴다
        course.Close();
        if (course.Finale != null)
        {
            hands.Assembly.Begin(course.Finale);
        }
        completed = true;
        heading.text = "실습 완료";
        progress.text = result;
        hint.text = "[R]  처음부터 다시 하기";
    }

    private void Stop()
    {
        if (course == null)
        {
            return;
        }
        Discard();
        panel.SetActive(false);
    }

    // 진행을 끝내고 빌린 도구를 돌려받는다
    private void Close()
    {
        course.ProgressChanged -= OnProgress;
        tools.End();
        gauge.Show(null, 0f, 0f);
        // 손에 든 실습 쓰레기와 보자기를 비운다
        hands.EmptyHands();
        finished = false;
    }

    private void Discard()
    {
        Close();
        course.Discard();
        course = null;
        completed = false;
    }
}
