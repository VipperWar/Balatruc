using System.Collections.Generic;
using Balatruc.Core.Items;
using UnityEngine;
using UnityEngine.Serialization;

namespace Balatruc.Data
{
    /// <summary>
    /// Un objeto: los datos comunes de LootDefinition (nombre, rareza, precio...), su tipo (pasivo, activo o
    /// instantáneo), la barra de carga si es activo, y lo que hace (lista de efectos). Las pools (LootTable) solo lo
    /// referencian, así que el mismo objeto puede salir en varias sin duplicarlo. Los objetos van en Content/Items.
    /// Guía: Assets/Docs/Objetos_Guia.md.
    /// </summary>
    [CreateAssetMenu(fileName = "Item_", menuName = "Balatruc/Objetos/Objeto")]
    public sealed class ItemDefinition : LootDefinition
    {
        [Tooltip("Pasivo: se queda toda la expedición y sus efectos se aplican al conseguirlo.\n" +
                 "Activo: va al recuadro del HUD y se usa con la barra de carga llena (solo cabe uno).\n" +
                 "Instantáneo: se aplica al cogerlo y desaparece (como las monedas); puede volver a salir.")]
        [FormerlySerializedAs("activation")]
        [SerializeField] private ItemKind kind;

        [Tooltip("Se gasta al usarlo: un solo uso y se pierde en la expedición. No tiene barra de carga.")]
        [SerializeField] private bool singleUse;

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

        public ItemKind Kind => kind;
        public bool IsActive => kind == ItemKind.Active;

        /// <summary>Activo de un solo uso: se pierde al usarlo y no tiene barra.</summary>
        public bool SingleUse => IsActive && singleUse;

        /// <summary>Activo con barra de carga.</summary>
        public bool HasChargeBar => IsActive && !singleUse;

        /// <summary>Partes de la barra (1..12).</summary>
        public int Charges => ActiveCharge.ClampParts(charges);

        /// <summary>Con más de 1 parte, siempre por victorias.</summary>
        public RechargeMode Recharge => Charges > 1 ? RechargeMode.Victories : recharge;

        public float RechargeSeconds => Mathf.Max(1f, rechargeSeconds);

        public IReadOnlyList<IItemEffect> Effects => effects;

        /// <summary>Aplica todos los efectos (al conseguirlo, o al usarlo si es activo).</summary>
        public void Apply(IItemContext context)
        {
            foreach (var effect in effects)
                effect?.Apply(context);
        }
    }
}
