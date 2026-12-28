using System;
using System.Linq;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 상점 안에서 라이선스 실습을 진행하고 마친 단계를 기록한다. 상점을 나가면 중단되고, 마친 단계부터 이어할 수 있다.
public sealed class LicenseTraining : MonoBehaviour
{
    [SerializeField] private PlayerHands hands;
    // 상점 실내에 꺼 둔 실습 원본. 준비된 라이선스마다 하나씩 연결한다
    [SerializeField] private TrainingCourse[] courses;
    [SerializeField] private GameObject panel;
    [SerializeField] private Text heading;
    [SerializeField] private Text progress;
    [SerializeField, Min(0f)] private float resultSeconds = 5f;

    private readonly SerialDisposable hideTimer = new SerialDisposable();
    private UserManager user;
    private TrainingCourse course;
    private bool retraining;
    private bool finished;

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
    }

    private void OnDestroy()
    {
        hideTimer.Dispose();
    }

    public void Begin(string _licenseId)
    {
        Stop();
        TrainingCourse source = courses.First(_course => _course.LicenseId == _licenseId);
        course = Instantiate(source, source.transform.parent);
        // 재교육은 처음부터 다시 하고, 자격과 기록은 그대로 둔다
        retraining = user.HasLicense(_licenseId);
        course.Begin(_step => !retraining && user.IsStepTrained(_licenseId, _step));
        course.ProgressChanged += OnProgress;
        heading.text = EconomyCatalog.Licenses[_licenseId].Name + (retraining ? " 재교육" : " 실습");
        hideTimer.Disposable = Disposable.Empty;
        panel.SetActive(true);
        ShowProgress();
    }

    private void OnProgress()
    {
        string licenseId = course.LicenseId;
        int[] done = Enumerable.Range(0, course.StepCount).Where(course.IsDone).ToArray();
        foreach (int step in done)
        {
            user.CompleteTrainingStep(licenseId, step);
        }
        ShowProgress();
        finished = done.Length == course.StepCount;
    }

    private void ShowProgress()
    {
        progress.text = string.Join("     ", Enumerable.Range(0, course.StepCount).Select(course.Label));
    }

    private void Finish()
    {
        string result = retraining ? "모든 단계를 다시 마쳤습니다" : EconomyCatalog.Licenses[course.LicenseId].Name + " 자격을 얻었습니다";
        Discard();
        heading.text = "실습 완료";
        progress.text = result;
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
        // 손에 든 실습 쓰레기와 보자기를 비운다
        hands.EmptyHands();
        course.Discard();
        course = null;
        finished = false;
    }
}
