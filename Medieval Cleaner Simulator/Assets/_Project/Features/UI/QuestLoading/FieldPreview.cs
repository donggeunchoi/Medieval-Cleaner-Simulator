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
    [SerializeField] private Text place;
    [SerializeField] private Text area;
    [SerializeField] private GameObject details;
    private IDisposable transition;

    private void Start()
    {
        var row = CsvRows.Read(letters.text).Find(_row => _row[0] == letterId);
        var letter = new QuestLetter
        {
            Id = row[0],
            Place = row[3],
            Client = row[4],
            Story = row[5].Replace("\\n", "\n")
        };
        movement.enabled = false;
        hands.enabled = false;
        loading.Begin(letter, hands.transform, () => details.SetActive(true), () =>
        {
            place.text = letter.Place;
            area.text = $"의뢰 현장  ·  {letter.Id}";
        }, true);
        transition = Observable.EveryUpdate().Subscribe(_ =>
        {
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
        hands.enabled = true;
        movement.enabled = true;
    }

    private void OnDisable()
    {
        if (transition != null)
        {
            loading.gameObject.SetActive(false);
            Restore();
        }
    }
}
