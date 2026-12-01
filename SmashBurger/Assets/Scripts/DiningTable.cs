using UnityEngine;

namespace SmashBurger
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class DiningTable : MonoBehaviour
    {
        private const float barWidth = 1.35f;

        // Set the default on BurgerBreakout before Play, or override an individual table during Play.
        [SerializeField, Min(0.1f)] private float orderDurationSeconds = 60f;

        public float orderDuration
        {
            get => Mathf.Max(0.1f, orderDurationSeconds);
            set => orderDurationSeconds = Mathf.Max(0.1f, value);
        }

        public IngredientKind requestedIngredient { get; private set; }
        public Order currentOrder { get; private set; }
        public float remainingTime => Mathf.Max(0, orderDuration - (Time.time - orderStartedAt));

        private BurgerBreakout game;
        private SpriteRenderer tableTop;
        private SpriteRenderer timerFill;
        private TextMesh requestLabel;
        private GameObject requestArt;
        private float orderStartedAt;
        private bool hasOrder;
        private float flash;
        private Color flashColor = Color.white;

        public void Initialize(BurgerBreakout owner, float duration)
        {
            game = owner;
            orderDuration = duration;

            Color tableEdge = new Color32(174, 183, 178, 255);
            game.Shape("Left table leg", transform, new Vector2(-0.51f, -0.30f), new Vector2(0.11f, 0.26f), tableEdge, false, 2);
            game.Shape("Right table leg", transform, new Vector2(0.51f, -0.30f), new Vector2(0.11f, 0.26f), tableEdge, false, 2);
            tableTop = game.Shape("White dining table", transform, Vector2.zero, new Vector2(1.48f, 0.43f), Color.white, false, 3);
            // The steel edge strip doubles as the order-timer track.
            game.Shape("Table edge", transform, new Vector2(0, -0.22f), new Vector2(1.48f, 0.06f), tableEdge, false, 4);
            timerFill = game.Shape("Green order timer", transform, new Vector2(0, -0.22f),
                new Vector2(barWidth, 0.06f), BurgerBreakout.Green, false, 5);
            // Order display: big plated icon on the table, name sign above it in cream on the dark court.
            IngredientArt.BuildPlate(game, transform, new Vector2(0, 0.01f), 6);
            requestLabel = game.Label("", transform, new Vector2(0, 0.45f), 0.08f, BurgerBreakout.Cream);

            BoxCollider2D hitbox = GetComponent<BoxCollider2D>();
            hitbox.size = new Vector2(1.48f, 0.43f);
            hitbox.sharedMaterial = game.BounceMaterial;
            ResetOrder();
        }

        public void ResetOrder()
        {
            if (hasOrder) game.Scoring.CancelOrder(currentOrder);
            IngredientKind next;
            do
            {
                next = IngredientInfo.ForRackSlot(Random.Range(0, IngredientInfo.orderableCount));
            } while (hasOrder && next == requestedIngredient);

            requestedIngredient = next;
            hasOrder = true;
            orderStartedAt = Time.time;
            currentOrder = game.Scoring.PlaceOrder(next, orderStartedAt, orderDuration);
            requestLabel.text = IngredientInfo.Name(next).ToUpperInvariant();
            if (requestArt != null)
            {
                requestArt.SetActive(false);
                Destroy(requestArt);
            }
            requestArt = IngredientArt.Build(game, transform, next, 0.34f, 7);
            requestArt.transform.localPosition = new Vector2(0, 0.01f);
            UpdateTimerBar();
        }

        /// <summary>Closes the table for the title screen: no request and no running timer.</summary>
        public void ClearOrder()
        {
            if (hasOrder) game.Scoring.CancelOrder(currentOrder);
            hasOrder = false;
            currentOrder = default;
            if (requestArt != null)
            {
                requestArt.SetActive(false);
                Destroy(requestArt);
                requestArt = null;
            }
            if (requestLabel != null) requestLabel.text = "WAITING";
            flash = 0;
            if (tableTop != null) tableTop.color = Color.white;
            timerFill.transform.localScale = new Vector3(barWidth, 0.06f, 1);
            timerFill.transform.localPosition = new Vector2(0, -0.22f);
        }

        private void Update()
        {
            SyncFlash();
            if (!hasOrder || !game.isPlaying) return;
            SyncOrderDuration();
            if (remainingTime <= 0) ExpireOrder();
            UpdateTimerBar();
        }

        /// <summary>Flashes the tabletop so the player can see which table reacted and why.</summary>
        public void Flash(Color color)
        {
            flash = 0.5f;
            flashColor = color;
        }

        private void SyncFlash()
        {
            if (tableTop == null) return;
            flash = Mathf.Max(0, flash - Time.deltaTime);
            tableTop.color = flash > 0 ? Color.Lerp(Color.white, flashColor, flash * 2f) : Color.white;
        }

        private void SyncOrderDuration()
        {
            // Inspector edits during Play should change both the visible bar and scoring deadline.
            if (Mathf.Approximately(currentOrder.Patience, orderDuration)) return;
            game.Scoring.CancelOrder(currentOrder);
            currentOrder = game.Scoring.PlaceOrder(requestedIngredient, orderStartedAt, orderDuration);
        }

        private void UpdateTimerBar()
        {
            float width = barWidth * Mathf.Clamp01(remainingTime / orderDuration);
            timerFill.transform.localScale = new Vector3(width, 0.06f, 1);
            timerFill.transform.localPosition = new Vector2((width - barWidth) * 0.5f, -0.22f);
        }

        private void ExpireOrder()
        {
            game.FailOrder(requestedIngredient);
            ResetOrder();
        }

        public bool TryDeliver(BreakoutBall ball)
        {
            if (!game.isPlaying || ball == null || !ball.gameObject.activeInHierarchy || ball.IsHeld
                || ball.State == FoodState.Knockdown)
                return false;
            SyncOrderDuration();
            if (remainingTime <= 0)
            {
                ExpireOrder();
                return false;
            }
            if (ball.State != FoodState.Cooked)
            {
                if (!ball.complainedSincePaddle)
                {
                    ball.complainedSincePaddle = true;
                    game.Feedback("STILL RAW - bounce it off the paddle to cook", BurgerBreakout.RawRed);
                    Flash(BurgerBreakout.RawRed);
                }
                return false;
            }
            if (ball.Ingredient != requestedIngredient)
            {
                if (!ball.complainedSincePaddle)
                {
                    ball.complainedSincePaddle = true;
                    DeliveryResult wrong = game.Scoring.DeliverOrder(currentOrder, ball.Ingredient);
                    if (wrong.Scored)
                    {
                        game.Feedback("WRONG ORDER - this table wants " + IngredientInfo.Name(requestedIngredient).ToUpperInvariant(),
                            BurgerBreakout.RawRed);
                        Flash(BurgerBreakout.RawRed);
                    }
                }
                return false;
            }

            DeliveryResult result = game.Scoring.DeliverOrder(currentOrder, ball.Ingredient);
            if (!result.Scored || !result.Correct) return false;
            game.Feedback("SERVED " + IngredientInfo.Name(ball.Ingredient).ToUpperInvariant()
                + "  +" + result.Points, BurgerBreakout.Green);
            Flash(BurgerBreakout.Green);
            ball.Retire();
            ResetOrder();
            return true;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            BreakoutBall ball = collision.gameObject.GetComponent<BreakoutBall>();
            if (ball != null) TryDeliver(ball);
        }
    }
}
