using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BlackjackMinigame : MonoBehaviour
{
    // ====== UI ======
    [Header("UI Refs (assign in Inspector)")]
    [SerializeField] private TextMeshProUGUI dealerLabel;
    [SerializeField] private TextMeshProUGUI dealerHandText;
    [SerializeField] private TextMeshProUGUI playerLabel;
    [SerializeField] private TextMeshProUGUI playerHandText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Button dealButton;
    [SerializeField] private Button hitButton;
    [SerializeField] private Button standButton;

    // NEW: optional betting + encryption UI
    [Header("Betting")]
    [SerializeField] private TMP_InputField betInput;                  // optional; leave null to use defaultBet
    [SerializeField] private int defaultBet = 10;                      // used if no input
    [SerializeField] private TextMeshProUGUI encryptionText;           // optional live label (e.g., "Encryption: 90/100")

    // ====== Gameplay ======
    private enum State { Idle, Dealing, PlayerTurn, DealerTurn, RoundOver }
    private State state = State.Idle;

    private struct Card
    {
        public Suit suit;
        public Rank rank;
        public Card(Suit s, Rank r) { suit = s; rank = r; }
    }

    private enum Suit { Clubs, Diamonds, Hearts, Spades }
    private enum Rank { Two = 2, Three, Four, Five, Six, Seven, Eight, Nine, Ten, Jack = 11, Queen = 12, King = 13, Ace = 14 }

    private List<Card> deck = new();
    private List<Card> player = new();
    private List<Card> dealer = new();
    private System.Random rng = new System.Random();

    // Settings
    [Header("Rules")]
    [Tooltip("If true, dealer hits on soft 17. If false, dealer stands on all 17.")]
    public bool dealerHitsSoft17 = false;

    // NEW: bank + bet
    private int currentBet = 0;
    private EncryptionBank Bank => EncryptionBank.Instance;

    void Awake()
    {
        // Wire buttons
        dealButton.onClick.AddListener(OnPressDeal);
        hitButton.onClick.AddListener(OnPressHit);
        standButton.onClick.AddListener(OnPressStand);
        ResetTableUI();
    }

    void OnEnable()
    {
        // Subscribe to bank changes (for live label)
        if (Bank != null) Bank.Changed += OnBankChanged;
        UpdateEncryptionUI();
    }

    void OnDisable()
    {
        if (Bank != null) Bank.Changed -= OnBankChanged;
    }

    // ====== Public entry (call this when you open your hacking panel) ======
    public void StartBlackjack()
    {
        state = State.Idle;
        statusText.text = "Enter your bet, then press Deal.";
        UpdateEncryptionUI();
        SetButtons(deal: true, hit: false, stand: false);
    }

    // ====== Buttons ======
    private void OnPressDeal()
    {
        if (state != State.Idle && state != State.RoundOver) return;

        // Validate bet before dealing
        if (!PrepareBet()) return;

        state = State.Dealing;
        BuildAndShuffleDeck();
        player.Clear(); dealer.Clear();

        // Initial deal
        DrawTo(player);
        DrawTo(dealer); // engine up card
        DrawTo(player);
        DrawTo(dealer); // engine hole card (hidden in UI until engine's turn)

        // Check naturals
        bool pSoft; int pVal = HandValue(player, out pSoft);
        bool dSoft; int dVal = HandValue(dealer, out dSoft);

        UpdateTableUI(hideDealerHole: true);

        if (IsBlackjack(player) || IsBlackjack(dealer))
        {
            state = State.RoundOver;
            UpdateTableUI(hideDealerHole: false);

            if (IsBlackjack(player) && IsBlackjack(dealer))
            {
                statusText.text = "Push! Both have Blackjack.";
                // no bank change
            }
            else if (IsBlackjack(player))
            {
                statusText.text = "Blackjack! You win.";
                BankAdd(currentBet);
            }
            else
            {
                statusText.text = "Validation engine Blackjack. You lose.";
                BankSpend(currentBet); // triggers game over if this hits 0
            }

            UpdateEncryptionUI();
            SetButtons(deal: true, hit: false, stand: false);
            return;
        }

        state = State.PlayerTurn;
        statusText.text = "Your turn: Hit or Stand?";
        SetButtons(deal: false, hit: true, stand: true);
    }

    private void OnPressHit()
    {
        if (state != State.PlayerTurn) return;
        DrawTo(player);

        bool soft; int val = HandValue(player, out soft);
        UpdateTableUI(hideDealerHole: true);

        if (val > 21)
        {
            state = State.RoundOver;
            statusText.text = "Bust! You lose.";
            BankSpend(currentBet); // settle immediately on player bust
            UpdateEncryptionUI();
            UpdateTableUI(hideDealerHole: false);
            SetButtons(deal: true, hit: false, stand: false);
        }
    }

    private void OnPressStand()
    {
        if (state != State.PlayerTurn) return;
        state = State.DealerTurn;
        DealerPlay();
    }

    // ====== Core flow ======
    private void DealerPlay()
    {
        // Reveal hole card
        UpdateTableUI(hideDealerHole: false);

        while (true)
        {
            bool soft; int total = HandValue(dealer, out soft);
            if (total > 21) break; // engine busts
            if (total > 17) break; // 18+
            if (total == 17)
            {
                if (soft && dealerHitsSoft17) { DrawTo(dealer); continue; }
                else break; // stand on (soft) 17 depending on rule
            }
            DrawTo(dealer);
        }

        EndRound();
    }

    private void EndRound()
    {
        state = State.RoundOver;
        bool pSoft; int pVal = HandValue(player, out pSoft);
        bool dSoft; int dVal = HandValue(dealer, out dSoft);

        string result;
        bool playerWins = false;
        bool playerLoses = false;

        if (pVal > 21)
        {
            result = "Bust! You lose.";
            playerLoses = true; // (normally handled in OnPressHit)
        }
        else if (dVal > 21)
        {
            result = "Validation engine busts. You win!";
            playerWins = true;
        }
        else if (pVal > dVal)
        {
            result = "You win!";
            playerWins = true;
        }
        else if (pVal < dVal)
        {
            result = "You lose.";
            playerLoses = true;
        }
        else
        {
            result = "Push.";
        }

        // Settle (avoid double-settle: player bust is usually handled earlier)
        if (playerWins) BankAdd(currentBet);
        else if (playerLoses && state == State.RoundOver) BankSpend(currentBet);

        statusText.text = result;
        UpdateTableUI(hideDealerHole: false);
        UpdateEncryptionUI();
        SetButtons(deal: true, hit: false, stand: false);
    }

    // ====== Helpers ======
    private void BuildAndShuffleDeck()
    {
        deck.Clear();
        foreach (Suit s in System.Enum.GetValues(typeof(Suit)))
            foreach (Rank r in System.Enum.GetValues(typeof(Rank)))
                deck.Add(new Card(s, r));
        // Fisher–Yates
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
    }

    private void DrawTo(List<Card> hand)
    {
        if (deck.Count == 0) BuildAndShuffleDeck();
        hand.Add(deck[deck.Count - 1]);
        deck.RemoveAt(deck.Count - 1);
    }

    private bool IsBlackjack(List<Card> hand)
    {
        if (hand.Count != 2) return false;
        bool soft; int v = HandValue(hand, out soft);
        return v == 21;
    }

    private int HandValue(List<Card> hand, out bool soft)
    {
        int total = 0;
        int aces = 0;
        for (int i = 0; i < hand.Count; i++)
        {
            var c = hand[i];
            switch (c.rank)
            {
                case Rank.Ace: aces++; total += 11; break;
                case Rank.King:
                case Rank.Queen:
                case Rank.Jack: total += 10; break;
                default: total += (int)c.rank; break; // 2..10 map directly
            }
        }
        // Downgrade Aces from 11 -> 1 as needed
        while (total > 21 && aces > 0)
        {
            total -= 10;
            aces--;
        }
        soft = (aces > 0); // any Ace still counted as 11
        return total;
    }

    private string CardToString(Card c)
    {
        // Rank (unchanged)
        string r;
        switch (c.rank)
        {
            case Rank.Ace: r = "A"; break;
            case Rank.King: r = "K"; break;
            case Rank.Queen: r = "Q"; break;
            case Rank.Jack: r = "J"; break;
            default: r = ((int)c.rank).ToString(); break;
        }

        // Super-compatible, computery-ish shapes (Geometric Shapes block):
        // Spades=▲ (U+25B2), Hearts=● (U+25CF), Diamonds=◆ (U+25C6), Clubs=■ (U+25A0)
        string s;
        switch (c.suit)
        {
            case Suit.Spades: s = "▲"; break;
            case Suit.Hearts: s = "●"; break;
            case Suit.Diamonds: s = "◆"; break;
            default: s = "■"; break;
        }

        return r + s; // e.g., "A▲", "10■", "K◆"
    }

    private string HandToString(List<Card> hand)
    {
        var parts = new List<string>(hand.Count);
        for (int i = 0; i < hand.Count; i++) parts.Add(CardToString(hand[i]));
        bool soft; int v = HandValue(hand, out soft);
        return string.Join(" ", parts) + $"  [{v}{(soft ? " (soft)" : "")}]";
    }

    private void UpdateTableUI(bool hideDealerHole)
    {
        if (hideDealerHole && dealer.Count >= 2)
        {
            // Show first card + hidden hole card
            dealerLabel.text = "Validation Engine (key hidden)";
            dealerHandText.text = CardToString(dealer[0]) + " ??";
        }
        else
        {
            dealerLabel.text = "Validation Engine";
            dealerHandText.text = HandToString(dealer);
        }

        playerLabel.text = "Spoof";
        playerHandText.text = HandToString(player);
    }

    private void ResetTableUI()
    {
        dealerLabel.text = "Validation Engine";
        playerLabel.text = "Spoof";
        dealerHandText.text = "";
        playerHandText.text = "";
        statusText.text = "Ready.";
        UpdateEncryptionUI();
        SetButtons(deal: true, hit: false, stand: false);
    }

    private void SetButtons(bool deal, bool hit, bool stand)
    {
        dealButton.interactable = deal;
        hitButton.interactable = hit;
        standButton.interactable = stand;
    }

    // ====== Betting / Bank helpers ======
    private bool PrepareBet()
    {
        // If no bank, just use defaultBet (useful for testing)
        if (Bank == null)
        {
            currentBet = Mathf.Max(1, defaultBet);
            return true;
        }

        // Parse bet if there's an input; otherwise use defaultBet
        int bet = defaultBet;
        if (betInput != null && !string.IsNullOrEmpty(betInput.text))
        {
            int parsed;
            if (int.TryParse(betInput.text, out parsed)) bet = parsed;
        }

        // Clamp to available encryption
        int maxBet = Mathf.Max(0, Bank.Current);
        if (maxBet <= 0)
        {
            statusText.text = "No encryption left.";
            UpdateEncryptionUI();
            return false; // EncryptionBank should trigger game over anyway
        }

        bet = Mathf.Clamp(bet, 1, maxBet);
        currentBet = bet;
        return true;
    }

    private void BankAdd(int amount)
    {
        if (amount <= 0) return;
        if (Bank != null) Bank.Add(amount);
    }

    private void BankSpend(int amount)
    {
        if (amount <= 0) return;
        if (Bank != null) Bank.TrySpend(amount); // EncryptionBank handles 0 → game over
    }

    private void OnBankChanged(int _)
    {
        UpdateEncryptionUI();
    }

    private void UpdateEncryptionUI()
    {
        if (encryptionText == null) return;
        if (Bank == null) { encryptionText.text = "Encryption: —"; return; }
        encryptionText.text = $"Encryption: {Bank.Current}/{Bank.Max}";
    }
}
