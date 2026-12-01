using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SmashBurger.Tests
{
    /// <summary>Throwaway auto-playtest: drives the real loop end-to-end and probes failure modes.</summary>
    public sealed class PrototypePlaytest
    {
        private static readonly FieldInfo TargetX =
            typeof(BurgerBreakout).GetField("targetX", BindingFlags.Instance | BindingFlags.NonPublic);

        private BurgerBreakout game;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            yield return new WaitForFixedUpdate();
            game = Object.FindFirstObjectByType<BurgerBreakout>();
            Assert.That(game, Is.Not.Null);
            game.StartGame();
            yield return new WaitForFixedUpdate();
        }

        private static IEnumerator Steps(int count)
        {
            for (int i = 0; i < count; i++) yield return new WaitForFixedUpdate();
        }

        private void SetTargetX(float x) => TargetX.SetValue(game, x);

        [UnityTest]
        public IEnumerator FullServeLoopThroughRealPhysics()
        {
            // The pickle launches at a fixed angle; park the paddle so that shot reaches the centre rack (x = 0).
            SetTargetX(-2.04f);
            yield return Steps(30);
            Assert.That(game.LauncherBall.IsHeld, Is.True);
            game.LauncherBall.Launch(BreakoutAim.FromPaddle(0.25f, 1f, 68f));

            BreakoutBall raw = null;
            for (int i = 0; i < 600 && raw == null; i++)
            {
                yield return new WaitForFixedUpdate();
                raw = Object.FindObjectsByType<BreakoutBall>(FindObjectsSortMode.None)
                    .FirstOrDefault(ball => ball.State == FoodState.Raw);
            }
            Assert.That(raw != null, Is.True, "The pickle should knock a rack item loose within 10s.");

            // Chase the falling raw food with the paddle until a real paddle bounce cooks it.
            for (int i = 0; i < 900 && raw != null && raw.State == FoodState.Raw; i++)
            {
                SetTargetX(raw.Body.position.x);
                yield return new WaitForFixedUpdate();
            }
            Assert.That(raw != null && raw.State == FoodState.Cooked, Is.True,
                "Food should be cooked by a real paddle bounce during the chase.");

            // Serve it with real physics into a table that asks for it. With 8 tables rolling 5
            // kinds, the cooked kind can legitimately have no taker, so steer one table's request.
            IngredientKind served = raw.Ingredient;
            DiningTable target = Object.FindObjectsByType<DiningTable>(FindObjectsSortMode.None)
                .FirstOrDefault(table => table.requestedIngredient == served);
            if (target == null)
            {
                target = Object.FindFirstObjectByType<DiningTable>();
                for (int i = 0; i < 40 && target.requestedIngredient != served; i++)
                    target.ResetOrder();
            }
            Assert.That(target.requestedIngredient, Is.EqualTo(served),
                "Re-rolling a table must eventually request the dish the test serves.");
            int scoreBefore = game.finalScore;
            Vector2 drop = (Vector2)target.transform.position + new Vector2(0, 0.7f);
            raw.Body.position = drop;
            raw.transform.position = drop;
            raw.Body.linearVelocity = new Vector2(0, -2);
            for (int i = 0; i < 240 && raw != null; i++) yield return new WaitForFixedUpdate();

            Assert.That(raw == null, Is.True, "A served dish must be retired by the table.");
            Assert.That(game.finalScore, Is.GreaterThan(scoreBefore), "Serving the matching dish must score.");
            Assert.That(target.requestedIngredient, Is.Not.EqualTo(served),
                "A served table must roll a fresh request.");
        }

        [UnityTest]
        public IEnumerator BallWedgedInTablePocketEscapesOrDrains()
        {
            // Drop a raw ball with zero sideways speed into the gap between two stacked tables:
            // it can bounce vertically there forever, out of the paddle's reach.
            BreakoutBall probe = game.SpawnBall(FoodState.Raw, new Vector2(8.15f, 3.15f), null, IngredientKind.Bun);
            probe.Launch(new Vector2(0, 1));

            float deadline = Time.time + 9f;
            while (Time.time < deadline)
            {
                yield return new WaitForFixedUpdate();
                if (probe == null) break; // retired by the drain: no longer stuck
                if (Mathf.Abs(probe.Body.position.x) < 6.9f) break; // escaped the table lane
            }
            bool freed = probe == null || Mathf.Abs(probe.Body.position.x) < 6.9f;
            Assert.That(freed, Is.True,
                "A ball wedged between tables must escape or drain instead of bouncing forever.");
        }

        [UnityTest]
        public IEnumerator ExpiredOrdersCountAsMissesAndReRoll()
        {
            DiningTable table = Object.FindFirstObjectByType<DiningTable>();
            IngredientKind before = table.requestedIngredient;
            int oldId = table.currentOrder.id;
            int missesBefore = game.failedOrders;

            table.orderDuration = 0.3f;
            yield return new WaitForSeconds(0.35f); // one expiry cycle only

            Assert.That(game.failedOrders, Is.GreaterThan(missesBefore), "An expired order must count as a miss.");
            Assert.That(table.currentOrder.id, Is.Not.EqualTo(oldId), "The table must roll a fresh order after expiry.");
            Assert.That(table.requestedIngredient, Is.Not.EqualTo(before), "Expiry must re-roll to a different request.");

            table.orderDuration = 60f;
            yield return new WaitForSeconds(0.1f);
            Assert.That(table.currentOrder.Patience, Is.EqualTo(60f).Within(0.01f),
                "Restoring the duration must hand the table a full fresh order.");
        }

        [UnityTest]
        public IEnumerator WrongTableDeliveryCountsAMistakeAndBouncesBack()
        {
            DiningTable table = Object.FindFirstObjectByType<DiningTable>();
            IngredientKind wrongKind = table.requestedIngredient == IngredientKind.Bacon
                ? IngredientKind.Bun
                : IngredientKind.Bacon;
            int oldId = table.currentOrder.id;
            int mistakesBefore = game.wrongDeliveries;

            BreakoutBall wrong = game.SpawnBall(FoodState.Cooked,
                (Vector2)table.transform.position + new Vector2(0, 0.7f), null, wrongKind);
            wrong.Launch(new Vector2(0, -1));
            for (int i = 0; i < 60 && game.wrongDeliveries == mistakesBefore; i++)
                yield return new WaitForFixedUpdate();

            Assert.That(game.wrongDeliveries, Is.EqualTo(mistakesBefore + 1), "A wrong dish must count as a mistake.");
            Assert.That(table.currentOrder.id, Is.EqualTo(oldId), "A wrong dish must not consume the table's order.");
            Assert.That(game.finalScore, Is.Zero, "Wrong dishes must not change the score.");
            Assert.That(wrong != null && wrong.gameObject.activeSelf, Is.True,
                "A bounced-back dish must stay in play.");
            wrong.Retire(); // end the visit before the bounce can land somewhere it would legitimately score
        }
    }
}
