using System;

namespace Balatruc.Core.Dialogue
{
    /// <summary>
    /// Expresión emocional de una intervención. Controla el retrato activo, el timbre vocal
    /// y la microanimación del bocadillo (rebote, sacudida, destello).
    /// </summary>
    public enum DialogueEmotion
    {
        Neutral = 0,
        Happy = 1,
        Curious = 2,
        Confident = 3,
        Surprised = 4,
        Worried = 5,
        Mischievous = 6,
        Defeated = 7
    }

    /// <summary>Lado de la caja donde se coloca el retrato del hablante.</summary>
    public enum DialogueSide
    {
        Left = 0,
        Right = 1,
        Center = 2
    }

    /// <summary>Timbre procedural de los blips de voz del hablante.</summary>
    public enum DialogueVoiceStyle
    {
        Soft = 0,
        Energetic = 1,
        Mischievous = 2,
        Wise = 3,
        Dog = 4,
        Narrator = 5
    }

    /// <summary>Condición que debe cumplirse para poder elegir una opción de diálogo.</summary>
    public enum DialogueConditionKind
    {
        None = 0,
        MinChickpeas = 1,
        MinKeys = 2,
        HasNoCompanion = 3,
        HasCompanion = 4,
        FlagSet = 5,
        FlagNotSet = 6
    }

    /// <summary>Consecuencia jugable que aplica una elección o un nodo (GDD 8.4 y 9.1).</summary>
    public enum DialogueEffectKind
    {
        None = 0,
        GiveChickpeas = 1,
        SpendChickpeas = 2,
        GiveKeys = 3,
        OfferPoolLoot = 4,
        OfferSpecificLoot = 5,
        StartDuel = 6,
        OpenShop = 7,
        RevealSecretHint = 8,
        SetFlag = 9
    }

    /// <summary>Regla de disponibilidad de una opción de diálogo.</summary>
    [Serializable]
    public struct DialogueCondition
    {
        public DialogueConditionKind kind;
        public int intValue;
        public string flagKey;

        public static DialogueCondition None => default;

        public static DialogueCondition MinChickpeas(int amount) => new DialogueCondition
        {
            kind = DialogueConditionKind.MinChickpeas,
            intValue = amount
        };

        public static DialogueCondition MinKeys(int amount) => new DialogueCondition
        {
            kind = DialogueConditionKind.MinKeys,
            intValue = amount
        };

        public static DialogueCondition HasNoCompanion() => new DialogueCondition
        {
            kind = DialogueConditionKind.HasNoCompanion
        };

        public static DialogueCondition FlagSet(string key) => new DialogueCondition
        {
            kind = DialogueConditionKind.FlagSet,
            flagKey = key ?? ""
        };
    }

    /// <summary>Efecto concreto de juego disparado por una decisión o nodo de diálogo.</summary>
    [Serializable]
    public struct DialogueEffect
    {
        public DialogueEffectKind kind;
        public int intValue;
        public string stringValue;

        public static DialogueEffect None => default;

        public static DialogueEffect GiveChickpeas(int amount) => new DialogueEffect
        {
            kind = DialogueEffectKind.GiveChickpeas,
            intValue = amount
        };

        public static DialogueEffect SpendChickpeas(int amount) => new DialogueEffect
        {
            kind = DialogueEffectKind.SpendChickpeas,
            intValue = amount
        };

        public static DialogueEffect GiveKeys(int amount) => new DialogueEffect
        {
            kind = DialogueEffectKind.GiveKeys,
            intValue = amount
        };

        public static DialogueEffect OfferPoolLoot(string poolId = "") => new DialogueEffect
        {
            kind = DialogueEffectKind.OfferPoolLoot,
            stringValue = poolId ?? ""
        };

        public static DialogueEffect OfferSpecificLoot(string lootId) => new DialogueEffect
        {
            kind = DialogueEffectKind.OfferSpecificLoot,
            stringValue = lootId ?? ""
        };

        public static DialogueEffect StartDuel(string rivalId = "") => new DialogueEffect
        {
            kind = DialogueEffectKind.StartDuel,
            stringValue = rivalId ?? ""
        };

        public static DialogueEffect OpenShop() => new DialogueEffect
        {
            kind = DialogueEffectKind.OpenShop
        };

        public static DialogueEffect RevealSecretHint() => new DialogueEffect
        {
            kind = DialogueEffectKind.RevealSecretHint
        };

        public static DialogueEffect SetFlag(string key) => new DialogueEffect
        {
            kind = DialogueEffectKind.SetFlag,
            stringValue = key ?? ""
        };
    }

    /// <summary>Resultado de evaluar si una opción de diálogo está disponible para el jugador.</summary>
    public readonly struct DialogueChoiceEvaluation
    {
        public readonly bool Available;
        public readonly int MissingAmount;
        public readonly DialogueConditionKind FailedCondition;

        public DialogueChoiceEvaluation(bool available, DialogueConditionKind failedCondition = DialogueConditionKind.None, int missingAmount = 0)
        {
            Available = available;
            FailedCondition = failedCondition;
            MissingAmount = missingAmount;
        }

        public static DialogueChoiceEvaluation Ok => new DialogueChoiceEvaluation(true);
    }

    /// <summary>Resultado textual breve que se muestra tras aplicar un efecto (ej. «+12 garbanzos»).</summary>
    public readonly struct DialogueEffectResult
    {
        public readonly bool Applied;
        public readonly DialogueEffectKind Kind;
        public readonly string Summary;

        public DialogueEffectResult(bool applied, DialogueEffectKind kind, string summary)
        {
            Applied = applied;
            Kind = kind;
            Summary = summary ?? "";
        }

        public static DialogueEffectResult Empty => new DialogueEffectResult(false, DialogueEffectKind.None, "");
    }
}
