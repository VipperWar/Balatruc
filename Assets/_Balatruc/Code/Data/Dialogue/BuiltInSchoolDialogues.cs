using System.Collections.Generic;
using Balatruc.Core.Dialogue;
using UnityEngine;

namespace Balatruc.Data
{
    /// <summary>
    /// Repertorio inicial de 7 personajes y 6 conversaciones del colegio (GDD §6, §8 y Design System §11).
    /// Sirve tanto para generar los ScriptableObjects editables en Content/Dialogues y Content/Npcs
    /// como de respaldo automático en Play Mode si todavía no existe Resources/DialogueCatalog.asset.
    /// </summary>
    public static class BuiltInSchoolDialogues
    {
        public sealed class Bundle
        {
            public NpcDefinition Nino;
            public NpcDefinition Pau;
            public NpcDefinition Trufa;
            public NpcDefinition Coleccionista;
            public NpcDefinition Chivato;
            public NpcDefinition Campeon;
            public NpcDefinition Abuela;

            public List<NpcDefinition> AllNpcs;
            public List<DialogueSequence> EventDialogues;
            public List<DialogueSequence> SpecialDialogues;
        }

        public static DialogueCatalog CreateRuntimeCatalog()
        {
            var bundle = BuildInMemory(portraitResolver: LoadResourcePortrait);
            var catalog = ScriptableObject.CreateInstance<DialogueCatalog>();
            catalog.name = "DialogueCatalog (Runtime)";
            catalog.hideFlags = HideFlags.DontSave;
            catalog.SetUp(bundle.Nino, bundle.AllNpcs, bundle.EventDialogues, bundle.SpecialDialogues);
            return catalog;
        }

        private static Sprite LoadResourcePortrait(string key)
        {
            return Resources.Load<Sprite>($"DialoguePortraits/{key}");
        }

        public static Bundle BuildInMemory(System.Func<string, Sprite> portraitResolver = null)
        {
            Sprite Portrait(string key) => portraitResolver != null ? portraitResolver(key) : null;

            // Paletas oficiales del Design System §3.6 y §3.5.
            var nino = MakeNpc("npc_nino", "El niño", "Aspirante del recreo",
                Hex(0xC59E49), Hex(0xDD7537), DialogueVoiceStyle.Soft, 1.18f,
                NpcPlaceholderArchetype.Student, 1.25f, Portrait("portrait_nino"));

            var pau = MakeNpc("npc_pau", "Pau, el de las señas", "Acompañante · Ojo clínico",
                Hex(0x4E8A3A), Hex(0xEF7D1A), DialogueVoiceStyle.Mischievous, 1.24f,
                NpcPlaceholderArchetype.Student, 1.28f, Portrait("portrait_pau"));

            var trufa = MakeNpc("npc_trufa", "Trufa", "Acompañante · Perrita del patio",
                Hex(0x8C5630), Hex(0xE04A1F), DialogueVoiceStyle.Dog, 1.15f,
                NpcPlaceholderArchetype.Dog, 0.72f, Portrait("portrait_trufa"));

            var coleccionista = MakeNpc("npc_coleccionista", "Marta, la Coleccionista", "Club de cromos del aula",
                Hex(0x8A5BC4), Hex(0xF9AC13), DialogueVoiceStyle.Energetic, 1.30f,
                NpcPlaceholderArchetype.Collector, 1.32f, Portrait("portrait_coleccionista"));

            var chivato = MakeNpc("npc_chivato", "Nico, el vigía", "Rumorólogo del pasillo",
                Hex(0x0C7FC7), Hex(0xFBEBC9), DialogueVoiceStyle.Mischievous, 1.10f,
                NpcPlaceholderArchetype.Merchant, 1.26f, Portrait("portrait_chivato"));

            var campeon = MakeNpc("npc_campeon", "El Campeón del Recreo", "Rey invicto del patio",
                Hex(0x0085D4), Hex(0xEBC22D), DialogueVoiceStyle.Energetic, 0.88f,
                NpcPlaceholderArchetype.Champion, 1.52f, Portrait("portrait_campeon"));

            var abuela = MakeNpc("npc_abuela", "La abuela", "Maestra del Truc",
                Hex(0xA93636), Hex(0xFBEBC9), DialogueVoiceStyle.Wise, 0.84f,
                NpcPlaceholderArchetype.Grandma, 1.40f, Portrait("portrait_abuela"));

            var dlgPau = BuildPauDialogue(nino, pau);
            var dlgTrufa = BuildTrufaDialogue(nino, trufa);
            var dlgColeccionista = BuildColeccionistaDialogue(nino, coleccionista);
            var dlgChivato = BuildChivatoDialogue(nino, chivato);
            var dlgCampeon = BuildCampeonDialogue(nino, campeon);
            var dlgAbuela = BuildAbuelaDialogue(nino, abuela);

            return new Bundle
            {
                Nino = nino,
                Pau = pau,
                Trufa = trufa,
                Coleccionista = coleccionista,
                Chivato = chivato,
                Campeon = campeon,
                Abuela = abuela,
                AllNpcs = new List<NpcDefinition> { nino, pau, trufa, coleccionista, chivato, campeon, abuela },
                EventDialogues = new List<DialogueSequence> { dlgPau, dlgTrufa, dlgColeccionista, dlgChivato },
                SpecialDialogues = new List<DialogueSequence> { dlgCampeon, dlgAbuela }
            };
        }

        // ------------------------------------------------------------------ 1. Pau, el de las señas
        private static DialogueSequence BuildPauDialogue(NpcDefinition nino, NpcDefinition pau)
        {
            var seq = ScriptableObject.CreateInstance<DialogueSequence>();
            seq.name = "DLG_Evento_Pau";
            seq.Configure(
                "dlg_evento_pau",
                "El rincón de las señas",
                isRepeatable: false,
                farewell: "¡Si ves que guiño el ojo izquierdo en el duelo, no me delates delante de la profe!",
                left: nino,
                right: pau,
                seqNodes: new List<DialogueNodeAsset>
                {
                    Node("n1", pau, DialogueSide.Right, DialogueEmotion.Mischievous,
                        "¡Eh, tú! Acércate sin hacer ruido... ¿Ves al de la esquina? Siempre levanta la ceja cuando lleva el <b>As de Espadas</b>.",
                        "n2"),
                    Node("n2", nino, DialogueSide.Left, DialogueEmotion.Curious,
                        "¿En serio? ¿Y te sabes las señas de todos los de esta planta?",
                        "n3"),
                    Node("n3", pau, DialogueSide.Right, DialogueEmotion.Confident,
                        "Me llaman <b>Pau, el de las señas</b> por algo. Si me dejas acompañarte, en cada duelo puedo chivarte qué cartas grandes esconde el rival.",
                        "",
                        new List<DialogueChoiceAsset>
                        {
                            Choice("¡Vente conmigo, Pau!",
                                "Reclutas a Pau (3 señas por duelo)",
                                "reclutado",
                                effect: DialogueEffect.OfferSpecificLoot("pau_el_de_las_senas"),
                                isPrimary: true),
                            Choice("Mejor dame solo unos garbanzos para el kiosco",
                                "+10 garbanzos a la bolsa",
                                "garbanzos",
                                effect: DialogueEffect.GiveChickpeas(10)),
                            Choice("Prefiero jugar sin pistas",
                                "Sin cambios · Te despides",
                                "rechazo")
                        }),
                    Node("reclutado", pau, DialogueSide.Right, DialogueEmotion.Happy,
                        "¡Trato hecho! En cuanto empiece un duelo, pulsa <b>C</b> cuando te toque decidir y te digo al oído qué cartas gordas lleva.",
                        ""),
                    Node("garbanzos", pau, DialogueSide.Right, DialogueEmotion.Happy,
                        "¡Listo como el hambre! Toma diez garbanzos que encontré debajo del radiador. ¡A ver qué sacas en el kiosco!",
                        ""),
                    Node("rechazo", pau, DialogueSide.Right, DialogueEmotion.Curious,
                        "Respetable, puro Truc de la vieja escuela. ¡Suerte ahí fuera, campeón!",
                        "")
                });
            return seq;
        }

        // ------------------------------------------------------------------ 2. Trufa, la perrita del patio
        private static DialogueSequence BuildTrufaDialogue(NpcDefinition nino, NpcDefinition trufa)
        {
            var seq = ScriptableObject.CreateInstance<DialogueSequence>();
            seq.name = "DLG_Evento_Trufa";
            seq.Configure(
                "dlg_evento_trufa",
                "La perrita del patio",
                isRepeatable: false,
                farewell: "¡Guau! (Trufa mueve la cola con un 7 de oros reluciente entre las patas).",
                left: nino,
                right: trufa,
                seqNodes: new List<DialogueNodeAsset>
                {
                    Node("n1", trufa, DialogueSide.Right, DialogueEmotion.Happy,
                        "¡Guau, guau! *Mueve el rabo tan rápido que levanta polvo del suelo. Lleva un naipe de <b>Oros</b> en la boca.*",
                        "n2"),
                    Node("n2", nino, DialogueSide.Left, DialogueEmotion.Surprised,
                        "¡Es Trufa! Ha vuelto a colarse desde el patio... y parece que le encantan las cartas.",
                        "n3"),
                    Node("n3", trufa, DialogueSide.Right, DialogueEmotion.Curious,
                        "*Inclina la cabeza y señala con la patita tu bolsillo de la merienda. Si te sigue, puede enterrar una carta en duelo y devolvértela en la siguiente mano.*",
                        "",
                        new List<DialogueChoiceAsset>
                        {
                            Choice("Darle 5 garbanzos de merienda",
                                "-5 garbanzos · Reclutas a Trufa (1 uso/duelo)",
                                "reclutada",
                                condition: DialogueCondition.MinChickpeas(5),
                                effect: DialogueEffect.SpendChickpeas(5),
                                isPrimary: true),
                            Choice("Acariciarle las orejas",
                                "+1 llave desenterrada",
                                "llave",
                                effect: DialogueEffect.GiveKeys(1)),
                            Choice("Dejarla jugando tranquila",
                                "Sin cambios",
                                "adioss")
                        }),
                    Node("reclutada", trufa, DialogueSide.Right, DialogueEmotion.Happy,
                        "¡GUAU! *Da dos vueltas en el sitio y se pega a tus zapatillas. ¡Trufa se une a la expedición!*",
                        "",
                        onEnterEffect: DialogueEffect.OfferSpecificLoot("trufa")),
                    Node("llave", trufa, DialogueSide.Right, DialogueEmotion.Happy,
                        "*Rasca el suelo feliz y deja caer una <b>llave dorada</b> brillante a tus pies antes de trotar por el pasillo.*",
                        ""),
                    Node("adioss", trufa, DialogueSide.Right, DialogueEmotion.Neutral,
                        "*Te dedica un ladrido suave y vuelve a tumbarse al sol junto a la ventana.*",
                        "")
                });
            return seq;
        }

        // ------------------------------------------------------------------ 3. La Coleccionista del aula
        private static DialogueSequence BuildColeccionistaDialogue(NpcDefinition nino, NpcDefinition col)
        {
            var seq = ScriptableObject.CreateInstance<DialogueSequence>();
            seq.name = "DLG_Evento_Coleccionista";
            seq.Configure(
                "dlg_evento_coleccionista",
                "El club de cromos del aula",
                isRepeatable: false,
                farewell: "Si consigues alguna carta especial con destello lavanda, ¡enséñamela antes de que suene el timbre!",
                left: nino,
                right: col,
                seqNodes: new List<DialogueNodeAsset>
                {
                    Node("n1", col, DialogueSide.Right, DialogueEmotion.Curious,
                        "¡Espera! Ese estuche de cartas... ¿no será la baraja clásica con cromos raros mezclados?",
                        "n2"),
                    Node("n2", nino, DialogueSide.Left, DialogueEmotion.Happy,
                        "¡Sí! Estoy montando mi mazo para llegar hasta el patio y retar al Campeón.",
                        "n3"),
                    Node("n3", col, DialogueSide.Right, DialogueEmotion.Confident,
                        "Entonces tenemos trato. Tengo una caja misteriosa del recreo y también me pica el gusanillo de echar un <b>Truc</b> rápido. ¿Qué eliges?",
                        "",
                        new List<DialogueChoiceAsset>
                        {
                            Choice("Abrir la caja misteriosa (8 garbanzos)",
                                "-8 garbanzos · Recibes un objeto del evento",
                                "caja",
                                condition: DialogueCondition.MinChickpeas(8),
                                effect: DialogueEffect.SpendChickpeas(8),
                                isPrimary: true),
                            Choice("Intercambiar apuntes de Envit",
                                "+12 garbanzos",
                                "apuntes",
                                effect: DialogueEffect.GiveChickpeas(12)),
                            Choice("¡Echemos un duelo ahora mismo!",
                                "Empieza un duelo de Truc",
                                "duelo",
                                effect: DialogueEffect.StartDuel("coleccionista"),
                                isDanger: true)
                        }),
                    Node("caja", col, DialogueSide.Right, DialogueEmotion.Happy,
                        "¡Ojo, que esta pieza no sale todos los días! Guárdala bien para el siguiente pasillo.",
                        "",
                        onEnterEffect: DialogueEffect.OfferPoolLoot("Pool_Eventos")),
                    Node("apuntes", col, DialogueSide.Right, DialogueEmotion.Happy,
                        "¡Brutal ese truco de contar 33 con el 7 y el 6! Te has ganado doce garbanzos por la clase magistral.",
                        ""),
                    Node("duelo", col, DialogueSide.Right, DialogueEmotion.Confident,
                        "¡Así me gusta! Baraja sobre el pupitre... ¡que empiece el duelo!",
                        "")
                });
            return seq;
        }

        // ------------------------------------------------------------------ 4. Nico, el vigía (sala secreta)
        private static DialogueSequence BuildChivatoDialogue(NpcDefinition nino, NpcDefinition chivato)
        {
            var seq = ScriptableObject.CreateInstance<DialogueSequence>();
            seq.name = "DLG_Evento_Chivatazo";
            seq.Configure(
                "dlg_evento_chivatazo",
                "El rumor del pasillo",
                isRepeatable: false,
                farewell: "Chssst... recuerda mirar bien las paredes que suenan huecas.",
                left: nino,
                right: chivato,
                seqNodes: new List<DialogueNodeAsset>
                {
                    Node("n1", chivato, DialogueSide.Right, DialogueEmotion.Worried,
                        "Pssst... ¿Has notado que en esta planta sobra una pared? Te juro que el conserje escondió una <b>sala secreta</b> detrás del corcho.",
                        "n2"),
                    Node("n2", nino, DialogueSide.Left, DialogueEmotion.Curious,
                        "¿Una sala secreta en el colegio? ¿Y cómo se abre?",
                        "n3"),
                    Node("n3", chivato, DialogueSide.Right, DialogueEmotion.Mischievous,
                        "Con las <b>Lentes de la verdad</b>... o con una buena llave para lo que hay dentro. Te cambio mi llave de repuesto por 6 garbanzos, o te cuento el atajo gratis.",
                        "",
                        new List<DialogueChoiceAsset>
                        {
                            Choice("Comprar la llave de repuesto (6 garbanzos)",
                                "-6 garbanzos · +1 llave",
                                "llave",
                                condition: DialogueCondition.MinChickpeas(6),
                                effect: DialogueEffect.SpendChickpeas(6),
                                isPrimary: true),
                            Choice("Compartir la merienda y escuchar el rumor",
                                "+8 garbanzos · Pista de sala secreta",
                                "rumor",
                                effect: DialogueEffect.GiveChickpeas(8)),
                            Choice("Seguir mi camino",
                                "Sin cambios",
                                "salir")
                        }),
                    Node("llave", chivato, DialogueSide.Right, DialogueEmotion.Happy,
                        "¡Aquí la tienes! Úsala con cabeza cuando encuentres una puerta o cofre con cerradura.",
                        "",
                        onEnterEffect: DialogueEffect.GiveKeys(1)),
                    Node("rumor", chivato, DialogueSide.Right, DialogueEmotion.Mischievous,
                        "¡Qué buena onda! Mira: las salas secretas siempre se abren desde una sala vecina. Toma ocho garbanzos por el bocadillo.",
                        "",
                        onEnterEffect: DialogueEffect.RevealSecretHint()),
                    Node("salir", chivato, DialogueSide.Right, DialogueEmotion.Neutral,
                        "Vale, vale, yo no he dicho nada... ¡suerte con el guardián de la salida!",
                        "")
                });
            return seq;
        }

        // ------------------------------------------------------------------ 5. El Campeón del Recreo (Jefe)
        private static DialogueSequence BuildCampeonDialogue(NpcDefinition nino, NpcDefinition campeon)
        {
            var seq = ScriptableObject.CreateInstance<DialogueSequence>();
            seq.name = "DLG_Jefe_Campeon";
            seq.Configure(
                "dlg_jefe_campeon",
                "Encuentro con el Campeón del Recreo",
                isRepeatable: true,
                farewell: "¡Cuando quieras revancha, aquí sigue mi corona de papel!",
                left: nino,
                right: campeon,
                seqNodes: new List<DialogueNodeAsset>
                {
                    Node("n1", campeon, DialogueSide.Right, DialogueEmotion.Confident,
                        "¡Alto ahí, novato! ¿Has llegado hasta el fondo del colegio solo para intentar quitarme la <b>Corona del Patio</b>?",
                        "n2"),
                    Node("n2", nino, DialogueSide.Left, DialogueEmotion.Curious,
                        "He ganado a todos los del pasillo. ¡Solo me quedas tú!",
                        "n3"),
                    Node("n3", campeon, DialogueSide.Right, DialogueEmotion.Mischievous,
                        "Ja! Nadie ha aguantado mi <b>Retruc</b> sin sudar. Demuéstrame si vienes a jugar de verdad o solo a mirar cromos.",
                        "",
                        new List<DialogueChoiceAsset>
                        {
                            Choice("«¡Truc y lo que haga falta!»",
                                "Empieza el duelo contra el Campeón",
                                "acepta",
                                isPrimary: true,
                                isDanger: true),
                            Choice("«Mi abuela me enseñó mejores faroles que los tuyos»",
                                "El Campeón se sorprende · +5 garbanzos de apuesta",
                                "farol",
                                effect: DialogueEffect.GiveChickpeas(5)),
                            Choice("«Dame un segundo para revisar mi mazo»",
                                "Vuelves a la sala sin empezar el duelo",
                                "espera")
                        }),
                    Node("farol", campeon, DialogueSide.Right, DialogueEmotion.Surprised,
                        "¡¿Qué?! ¡Nadie me habla así delante de la grada! Sube cinco garbanzos al bote y demuestra esas agallas en la mesa.",
                        "acepta"),
                    Node("acepta", campeon, DialogueSide.Right, DialogueEmotion.Confident,
                        "¡Silbato arriba! Reparte las cartas... ¡el patio entero está mirando!",
                        ""),
                    Node("espera", campeon, DialogueSide.Right, DialogueEmotion.Confident,
                        "Tómate tu tiempo con <b>Tab</b>. ¡Un campeón nunca gana por sorpresa!",
                        "")
                });
            return seq;
        }

        // ------------------------------------------------------------------ 6. Prólogo: La carta de la abuela
        private static DialogueSequence BuildAbuelaDialogue(NpcDefinition nino, NpcDefinition abuela)
        {
            var seq = ScriptableObject.CreateInstance<DialogueSequence>();
            seq.name = "DLG_Prologo_Abuela";
            seq.Configure(
                "dlg_prologo_abuela",
                "La baraja de la abuela",
                isRepeatable: true,
                farewell: "Recuerda, cariño: en el Truc no siempre gana la carta más alta, sino quien sabe leer una sonrisa.",
                left: nino,
                right: abuela,
                seqNodes: new List<DialogueNodeAsset>
                {
                    Node("n1", abuela, DialogueSide.Right, DialogueEmotion.Happy,
                        "Te dejo mi vieja baraja española encima del escritorio, cariño. Con ella aprendí a jugar al <b>Truc</b> cuando tenía tu edad.",
                        "n2"),
                    Node("n2", nino, DialogueSide.Left, DialogueEmotion.Surprised,
                        "¡Abuela! ¿Y todas estas cartas raras de dibujos que vienen guardadas en el estuche?",
                        "n3"),
                    Node("n3", abuela, DialogueSide.Right, DialogueEmotion.Mischievous,
                        "Esas son para que tú inventes tus propias reglas en el recreo. Llévate también un puñado de <b>garbanzos</b> de la suerte.",
                        "",
                        new List<DialogueChoiceAsset>
                        {
                            Choice("«¡Gracias, abuela! Voy a ganar el recreo»",
                                "+10 garbanzos de la suerte",
                                "fin",
                                effect: DialogueEffect.GiveChickpeas(10),
                                isPrimary: true),
                            Choice("«¿Algún consejo para el Envit?»",
                                "Consejo rápido de Truc",
                                "consejo")
                        }),
                    Node("consejo", abuela, DialogueSide.Right, DialogueEmotion.Happy,
                        "Dos cartas del mismo palo suman <b>20 puntos extra</b>. ¡Si llegas a 30 o más, canta Envit sin miedo y confía en tu mano!",
                        "fin"),
                    Node("fin", nino, DialogueSide.Left, DialogueEmotion.Happy,
                        "¡Mochila lista y baraja al bolsillo! ¡Allá vamos!",
                        "")
                });
            return seq;
        }

        // ------------------------------------------------------------------ Helpers
        private static NpcDefinition MakeNpc(
            string id, string displayName, string role, Color accent, Color secondary,
            DialogueVoiceStyle voice, float pitch, NpcPlaceholderArchetype archetype, float height, Sprite portrait)
        {
            var npc = ScriptableObject.CreateInstance<NpcDefinition>();
            npc.name = "NPC_" + id.Replace("npc_", "");
            npc.Configure(id, displayName, role, accent, secondary, voice, pitch, archetype, height, portrait);
            return npc;
        }

        private static DialogueNodeAsset Node(
            string id, NpcDefinition speaker, DialogueSide side, DialogueEmotion emotion,
            string text, string nextId, List<DialogueChoiceAsset> choices = null, DialogueEffect onEnterEffect = default)
        {
            return new DialogueNodeAsset
            {
                id = id,
                speaker = speaker,
                side = side,
                emotion = emotion,
                text = text,
                nextNodeId = nextId ?? "",
                onEnterEffect = onEnterEffect,
                choices = choices ?? new List<DialogueChoiceAsset>()
            };
        }

        private static DialogueChoiceAsset Choice(
            string label, string hint, string nextId,
            DialogueCondition condition = default, DialogueEffect effect = default,
            bool isPrimary = false, bool isDanger = false)
        {
            return new DialogueChoiceAsset
            {
                label = label,
                consequenceHint = hint,
                nextNodeId = nextId,
                condition = condition,
                effect = effect,
                isPrimary = isPrimary,
                isDanger = isDanger
            };
        }

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
