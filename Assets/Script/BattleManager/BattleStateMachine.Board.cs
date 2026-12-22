using UnityEngine;

public partial class BattleStateMachine
{
    [Header("Battle board artwork (optional)")]
    public Sprite enemyCardBack;
    private BattleBoardUI battleBoard;

    private void SetupBattleBoard()
    {
        if (battleBoard != null || playerHpText == null) return;
        battleBoard = gameObject.AddComponent<BattleBoardUI>();
        battleBoard.Initialize(this, playerHpText.canvas);
    }

    // Only public, applied statuses belong on the board. Hidden hand effects are excluded.
    public string[] GetBoardEffects(bool enemy)
    {
        float attack = enemy ? enemyState.attackMultiplier : pendingNextAttackMultiplier;
        float defense = enemy ? enemyState.defenseMultiplier : pendingNextDefenseMultiplier;
        int now = enemy ? enemyState.selfDamageThisTurnEnd : pendingSelfDamageThisPlayerTurnEnd;
        int next = enemy ? enemyState.selfDamageNextTurnEnd : pendingSelfDamageNextPlayerTurnEnd;
        int loss = Mathf.Max(0, enemy ? initialEnemyMaxHP - enemyMaxHP : initialPlayerMaxHP - playerMaxHP);
        var result = new System.Collections.Generic.List<string>(4);
        if (attack != 1f) result.Add($"つぎの\nコウゲキ\nx{attack:0.##}");
        if (defense != 1f) result.Add($"つぎの\nボウギョ\nx{defense:0.##}");
        if (now > 0 || next > 0)
            result.Add($"ダメージ\nいま {now}\nつぎ {next}");
        if (loss > 0) result.Add($"最大HP\n-{loss}");
        return result.ToArray();
    }
}
