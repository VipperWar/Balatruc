using System.Collections.Generic;
using Balatruc.Core.Items;
using UnityEngine;
using UnityEngine.Serialization;

namespace Balatruc.Data
{
    /// <summary>
    /// Un objeto: los datos comunes de LootDefinition (nombre, rareza, precio...), su tipo (pasivo, activo,
    /// instantáneo o acompañante), la barra de carga si es activo, los usos por duelo si es acompañante, y lo que
    /// hace (lista de efectos). Las pools (LootTable) solo lo referencian, así que el mismo objeto puede salir en
    /// varias sin duplicarlo. Los objetos van en Content/Items.
    /// Guía: Assets/Docs/Objetos_Guia.md.
    /// </summary>
    [CreateAssetMenu(fileName = "Item_", menuName = "Balatruc/Objetos/Objeto")]
    public sealed class ItemDefinition : LootDefinition
    {
        [Tooltip("Pasivo: se queda toda la expedición y sus efectos se aplican al conseguirlo.\n" +
                 "Activo: va al recuadro del HUD y se usa con la barra de carga llena (solo cabe uno).\n" +
                 "Instantáneo: se aplica al cogerlo y desaparece (como las monedas); puede volver a salir.\n" +
                 "Acompañante: interviene en el duelo unas veces por duelo (solo cabe uno).")]
        [FormerlySerializedAs("activation")]
        [SerializeField] private ItemKind kind;

        [Tooltip("Se gasta al usarlo: un solo uso y se pierde en la expedición.\n" +
                 "Activo: no tiene barra de carga. Acompañante: se marcha tras intervenir una vez.")]
        [SerializeField] private bool singleUse;

        [Tooltip("Acompañante: veces que puede intervenir en cada duelo. Se recupera al empezar el siguiente.")]
        [Range(1, MaxUsesPerDuel)] [SerializeField] private int usesPerDuel = 1;

        [Tooltip("Partes de la barra de carga. Se usa cuando está llena y se vacía al usarlo.")]
        [Range(1, ActiveCharge.MaxParts)] [SerializeField] private int charges = 1;

        [Tooltip("Solo con 1 parte. Victorias: se llena ganando un duelo. Tiempo: se llena explorando (y también ganando).\n" +
                 "Con más de 1 parte, siempre por victorias: 1 parte por rival normal y 2 por guardián o jefe.")]
        [SerializeField] private RechargeMode recharge = RechargeMode.Victories;

        [Tooltip("Segundos de exploración para llenar la barra (recarga por tiempo). No cuentan la pausa, los diálogos ni los duelos.")]
        [Min(1f)] [SerializeField] private float rechargeSeconds = 30f;

        [Tooltip("Lo que hace el objeto. Con + se añade uno y en el desplegable se elige el tipo. Se aplican en orden.")]
        [SubclassPicker]
        [SerializeReference] private List<IItemEffect> effects = new List<IItemEffect>();

        /// <summary>Máximo de intervenciones por duelo de un acompañante.</summary>
        public const int MaxUsesPerDuel = 5;

        public ItemKind Kind => kind;
        public bool IsActive => kind == ItemKind.Active;
        public bool IsCompanion => kind == ItemKind.Companion;

        /// <summary>Activo o acompañante de un solo uso: se pierde al usarlo (el activo no tiene barra).</summary>
        public bool SingleUse => (IsActive || IsCompanion) && singleUse;

        /// <summary>Acompañante: intervenciones por duelo (1 si es de un solo uso; 0 si no es acompañante).</summary>
        public int UsesPerDuel => !IsCompanion ? 0 : SingleUse ? 1 : Mathf.Clamp(usesPerDuel, 1, MaxUsesPerDuel);

        /// <summary>Activo con barra de carga.</summary>
        public bool HasChargeBar => IsActive && !singleUse;

        /// <summary>Partes de la barra (1..12).</summary>
        public int Charges => ActiveCharge.ClampParts(charges);

        /// <summary>Con más de 1 parte, siempre por victorias.</summary>
        public RechargeMode Recharge => Charges > 1 ? RechargeMode.Victories : recharge;

        public float RechargeSeconds => Mathf.Max(1f, rechargeSeconds);

        public IReadOnlyList<IItemEffect> Effects => effects;

        /// <summary>
        /// Aplica todos los efectos (al conseguirlo, o al usarlo si es activo o acompañante). Deja en la consola cada
        /// efecto que aplica (ItemLog).
        /// </summary>
        public void Apply(IItemContext context)
        {
            if (effects.Count == 0) ItemLog.Info($"  · {DisplayName}: no tiene efectos.");
            foreach (var effect in effects)
            {
                if (effect == null) continue;
                ItemLog.Info($"  · {DisplayName} → {ItemLog.LabelOf(effect)}");
                effect.Apply(context);
            }
        }

        /// <summary>El primer efecto que no deja usarlo ahora (IItemUseCondition), o null si se puede.</summary>
        public IItemEffect BlockingEffect(IItemContext context)
        {
            foreach (var effect in effects)
                if (effect is IItemUseCondition condition && !condition.CanApply(context)) return effect;
            return null;
        }
    }
}
