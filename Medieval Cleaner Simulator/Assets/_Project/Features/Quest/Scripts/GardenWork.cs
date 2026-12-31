using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// 조경 의뢰 현장에 들어가면 라이선스 실습에서 쓰던 도구를 빌려주고 할 일과 진행도를 보여 준다. 완료 판정은 QuestField가 한다.
public sealed class GardenWork : MonoBehaviour
{
    [SerializeField] private WorkCycle cycle;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private PracticeTools tools;
    // 라이선스 실습과 함께 쓰는 안내판. 실습과 의뢰는 동시에 하지 않는다
    [SerializeField] private GameObject panel;
    [SerializeField] private Text heading;
    [SerializeField] private Text progress;
    [SerializeField] private Text hint;

    private TrainingCourse course;
    private bool finished;

    private void Awake()
    {
        cycle.PlayerMoved += OnPlayerMoved;
    }

    private void OnDestroy()
    {
        cycle.PlayerMoved -= OnPlayerMoved;
    }

    private void OnPlayerMoved(bool _toField)
    {
        Stop();
        if (!_toField || !cycle.Field.Garden)
        {
            return;
        }
        course = cycle.Field.Garden;
        course.ProgressChanged += OnProgress;
        tools.Begin(course.PracticeTargets);
        heading.text = "조경 의뢰";
        OnProgress();
    }

    private void Update()
    {
        if (course == null)
        {
            return;
        }
        // 마지막 동작을 처리하는 도중에 도구를 거두지 않도록 다음 프레임에 마친다
        if (finished)
        {
            course.Close();
            Stop();
            return;
        }
        // 이동 화면과 메뉴에서는 감춘다
        panel.SetActive(hands.isActiveAndEnabled);
        hint.text = GameControls.Hint(tools.Message.Length > 0 ? tools.Message : course.CurrentHint);
    }

    private void OnProgress()
    {
        progress.text = string.Join("     ", Enumerable.Range(0, course.StepCount).Select(course.Label));
        finished = course.Remaining == 0;
    }

    private void Stop()
    {
        if (course == null)
        {
            return;
        }
        course.ProgressChanged -= OnProgress;
        course = null;
        finished = false;
        tools.End();
        panel.SetActive(false);
    }
}
