namespace ComboKnight.Core.Combat;

public enum BattleEventKind { Start, Action, Damage, Heal, Shield, Poison, Stun, Summon, Death, ComboReveal, End }

/// <summary>
/// Savaş günlüğünün bir satırı. UI bu olayları sırayla oynatır; simülasyon önceden tamamen hesaplanmıştır.
/// HpAfter, hedefin olay sonrası canıdır (UI'da can barı için).
/// </summary>
public sealed record BattleEvent(
    int Step,
    BattleEventKind Kind,
    string Text,
    int? SourceId = null,
    int? TargetId = null,
    double Amount = 0,
    double HpAfter = 0,
    double MaxHp = 0,
    string? ComboId = null);
