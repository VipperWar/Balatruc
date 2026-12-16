using System.Collections.Generic;
using Balatruc.Core.Dialogue;
using Balatruc.Data;
using NUnit.Framework;

namespace Balatruc.Tests
{
    public sealed class DialogueSystemTests
    {
        [Test]
        public void LinearDialogue_AdvancesThroughAllNodesAndFinishes()
        {
            var speaker = new DialogueSpeakerInfo("pau", "Pau");
            var graph = new DialogueGraphModel("linear", "Lineal", new[]
            {
                new DialogueNodeModel("n1", speaker, "Hola.", nextNodeId: "n2"),
                new DialogueNodeModel("n2", speaker, "¿Jugamos al Truc?", nextNodeId: "")
            });

            var session = new DialogueSession();
            bool finished = false;
            session.Finished += () => finished = true;

            Assert.IsTrue(session.Start(graph));
            Assert.AreEqual("n1", session.CurrentNode.Id);
            Assert.IsFalse(finished);

            Assert.IsTrue(session.Advance());
            Assert.AreEqual("n2", session.CurrentNode.Id);
            Assert.IsFalse(finished);

            Assert.IsTrue(session.Advance());
            Assert.IsFalse(session.IsActive);
            Assert.IsTrue(finished);
            CollectionAssert.AreEqual(new[] { "n1", "n2" }, session.VisitedNodeIds);
        }

        [Test]
        public void ChoiceCondition_BlocksWhenNotEnoughChickpeas_AndReportsMissingAmount()
        {
            var speaker = new DialogueSpeakerInfo("trufa", "Trufa");
            var graph = new DialogueGraphModel("cond", "Condición", new[]
            {
                new DialogueNodeModel("n1", speaker, "¿Le das merienda?", choices: new[]
                {
                    new DialogueChoiceModel(
                        "Dar 8 garbanzos",
                        "-8 garbanzos",
                        "ok",
                        condition: DialogueCondition.MinChickpeas(8),
                        effect: DialogueEffect.SpendChickpeas(8)),
                    new DialogueChoiceModel("Salir", "", "")
                }),
                new DialogueNodeModel("ok", speaker, "¡Guau!")
            });

            var ctx = new MemoryDialogueContext(chickpeas: 3);
            var session = new DialogueSession();
            session.Start(graph, ctx);

            var eval = session.EvaluateCondition(session.CurrentNode.Choices[0].Condition);
            Assert.IsFalse(eval.Available);
            Assert.AreEqual(DialogueConditionKind.MinChickpeas, eval.FailedCondition);
            Assert.AreEqual(5, eval.MissingAmount);

            // No permite elegir la opción bloqueada.
            Assert.IsFalse(session.Choose(0));
            Assert.AreEqual("n1", session.CurrentNode.Id);
            Assert.AreEqual(3, ctx.Chickpeas);

            // Con suficientes garbanzos sí avanza y cobra el coste.
            ctx.Chickpeas = 10;
            Assert.IsTrue(session.Choose(0));
            Assert.AreEqual("ok", session.CurrentNode.Id);
            Assert.AreEqual(2, ctx.Chickpeas);
        }

        [Test]
        public void Effects_ApplyOnChoiceAndOnNodeEnter()
        {
            var speaker = new DialogueSpeakerInfo("coleccionista", "Marta");
            var graph = new DialogueGraphModel("fx", "Efectos", new[]
            {
                new DialogueNodeModel("n1", speaker, "Elige trato", choices: new[]
                {
                    new DialogueChoiceModel(
                        "Comprar llave",
                        "-6 garbanzos",
                        "entrega",
                        condition: DialogueCondition.MinChickpeas(6),
                        effect: DialogueEffect.SpendChickpeas(6))
                }),
                new DialogueNodeModel(
                    "entrega",
                    speaker,
                    "Toma tu llave.",
                    onEnterEffect: DialogueEffect.GiveKeys(1))
            });

            var ctx = new MemoryDialogueContext(chickpeas: 12, keys: 0);
            var session = new DialogueSession();
            var summaries = new List<string>();
            session.EffectApplied += r => summaries.Add(r.Summary);

            session.Start(graph, ctx);
            Assert.IsTrue(session.Choose(0));

            Assert.AreEqual(6, ctx.Chickpeas);
            Assert.AreEqual(1, ctx.Keys);
            Assert.AreEqual(2, summaries.Count);
        }

        [Test]
        public void Validate_DetectsBrokenNodeLinksAndEmptyText()
        {
            var speaker = new DialogueSpeakerInfo("test", "Test");
            var broken = new DialogueGraphModel("broken", "Roto", new[]
            {
                new DialogueNodeModel("n1", speaker, "", nextNodeId: "fantasma")
            });

            var issues = broken.Validate();
            Assert.GreaterOrEqual(issues.Count, 2);
        }

        [Test]
        public void BuiltInSchoolDialogues_AllSixPassValidationWithZeroIssues()
        {
            var bundle = BuiltInSchoolDialogues.BuildInMemory();
            Assert.AreEqual(7, bundle.AllNpcs.Count);
            Assert.AreEqual(4, bundle.EventDialogues.Count);
            Assert.AreEqual(2, bundle.SpecialDialogues.Count);

            var all = new List<DialogueSequence>();
            all.AddRange(bundle.EventDialogues);
            all.AddRange(bundle.SpecialDialogues);

            foreach (var seq in all)
            {
                var graph = seq.ToGraphModel(bundle.Nino);
                var issues = graph.Validate();
                Assert.IsEmpty(issues, $"Errores en {seq.name}: {string.Join("; ", issues)}");
            }
        }
    }
}
