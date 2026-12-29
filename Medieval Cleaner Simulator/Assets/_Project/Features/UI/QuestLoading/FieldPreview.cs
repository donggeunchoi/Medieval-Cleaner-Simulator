using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 단독 현장에서는 게시판·보상 상태를 변경하지 않고 배치된 의뢰를 표시한다.
public sealed class FieldPreview : MonoBehaviour
{
    [SerializeField] private TextAsset letters;
    [SerializeField] private string letterId;
    [SerializeField] private QuestLoadingView loading;
    [SerializeField] private FirstPersonPlayer movement;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private Camera exteriorCamera;
    [SerializeField] private Text place;
    [SerializeField] private Text area;
    [SerializeField] private GameObject details;
    private IDisposable transition;

    private QuestLetter ReadLetter()
    {
        if (letters && !string.IsNullOrWhiteSpace(letterId))
        {
            try
            {
                var rows = CsvRows.Read(letters.text.TrimStart('\uFEFF'));
                var row = rows.Find(_row => _row.Length > 0 && _row[0] == letterId);
                if (row != null && row.Length >= 6 && !string.IsNullOrWhiteSpace(row[3]) &&
                    !string.IsNullOrWhiteSpace(row[4]) && !string.IsNullOrWhiteSpace(row[5]))
                {
                    return new QuestLetter
                    {
                        Id = letterId,
                        Place = row[3],
                        Client = row[4],
                        Story = row[5].Replace("\\n", "\n")
                    };
                }
            }
            catch (FormatException)
            {
                // 잘못된 CSV가 현장 진입 자체를 막지 않도록 아래 안내로 대체한다.
            }
        }
        Debug.LogWarning($"의뢰 {letterId}의 CSV 정보를 확인할 수 없습니다.", this);
        return new QuestLetter { Id = letterId, Place = "의뢰 현장", Story = "의뢰서 정보를 불러오지 못했습니다.", Client = "정보 없음" };
    }

    private void Awake()
    {
        StartPreview();
    }

    private void StartPreview()
    {
        var letter = ReadLetter();
        details.SetActive(false);
        var eyes = exteriorCamera ? exteriorCamera.transform : hands.transform;
        loading.Begin(letter, eyes, () =>
        {
            details.SetActive(true);
            return details;
        }, () =>
        {
            place.text = letter.Place;
            area.text = exteriorCamera ? $"의뢰지 외관  ·  {letter.Id}" : $"의뢰 현장  ·  {letter.Id}";
        }, true);
    }

    private void Start()
    {
        if (!exteriorCamera)
        {
            movement.enabled = false;
            hands.enabled = false;
        }
        transition = Observable.EveryUpdate().Subscribe(_ =>
        {
            if (loading.Delayed && Application.isFocused && UnityEngine.InputSystem.Keyboard.current?.rKey.wasPressedThisFrame == true)
            {
                loading.gameObject.SetActive(false);
                StartPreview();
                return;
            }
            if (loading.Advance(Time.unscaledDeltaTime))
            {
                Restore();
            }
        });
    }

    private void Restore()
    {
        transition?.Dispose();
        transition = null;
        if (hands)
        {
            hands.enabled = true;
        }
        if (movement)
        {
            movement.enabled = true;
        }
    }

    private void OnDisable()
    {
        if (transition != null)
        {
            if (loading)
            {
                loading.gameObject.SetActive(false);
            }
            Restore();
        }
    }
}
