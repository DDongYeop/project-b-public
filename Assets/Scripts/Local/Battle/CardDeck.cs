using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 클래시 로얄식 덱 순환. 손패 N장 + 뽑을 더미.
/// 시작할 때 덱 순서대로 앞 N장이 손패, 나머지가 더미가 된다 (무작위 없음).
/// 카드를 쓰면 그 카드는 더미 맨 뒤로 가고, 더미 맨 앞 카드가 빈 자리를 채운다 → 8장이 정해진 순서로 돈다.
/// 덱이 손패 장수 이하면 순환 없이 손패에 그대로 남는다.
/// </summary>
public class CardDeck
{
    /// <summary>true면 시작할 때 한 번 섞는다 (실제 클래시 로얄 방식). 지금은 덱 순서 그대로.</summary>
    private const bool ShuffleOnStart = false;

    private readonly List<Skill> hand = new();
    private readonly Queue<Skill> drawPile = new();

    public IReadOnlyList<Skill> Hand => hand;

    /// <summary>다음에 들어올 카드</summary>
    public Skill NextCard => drawPile.Count > 0 ? drawPile.Peek() : null;

    public void Initialize(IReadOnlyList<Skill> cards, int handSize)
    {
        hand.Clear();
        drawPile.Clear();

        var shuffled = new List<Skill>(cards);
#pragma warning disable CS0162 // ShuffleOnStart 상수 분기
        if (ShuffleOnStart)
        {
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }
        }
#pragma warning restore CS0162

        for (int i = 0; i < shuffled.Count; i++)
        {
            if (i < handSize)
                hand.Add(shuffled[i]);
            else
                drawPile.Enqueue(shuffled[i]);
        }
    }

    public bool TryGetCard(int handIndex, out Skill card)
    {
        card = handIndex >= 0 && handIndex < hand.Count ? hand[handIndex] : null;
        return card != null;
    }

    /// <summary>손패의 카드를 쓴 것으로 처리하고 다음 카드를 채운다.</summary>
    public void Use(int handIndex)
    {
        if (TryGetCard(handIndex, out var used) is false || drawPile.Count == 0)
            return;

        hand[handIndex] = drawPile.Dequeue();
        drawPile.Enqueue(used);
    }

    /// <summary>
    /// 대기할 때 호출. 손패 맨 왼쪽 카드를 쓰지 않고 덱 뒤로 보내고 다음 카드를 받는다.
    /// 쓸 카드가 없어서(예: 이동 카드가 덱에 묶임) 영영 막히는 것을 막는다.
    /// </summary>
    public void CycleFirst()
    {
        Use(0);
    }
}
