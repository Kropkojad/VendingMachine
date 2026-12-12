using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace AutomatDoNapojow
{
    public enum PaymentMethod
    {
        None,
        Cash,
        Card,
        Blik,
        VipPoints
    }

    public enum MessageType
    {
        Info,
        Success,
        Warning,
        Error
    }

    public enum PendingGameAfterKyc
    {
        None,
        Roulette,
        SlotMachine,
        Blackjack
    }

    public readonly record struct TextSpan(string Text, ConsoleColor? Color = null);

    public static class ConsoleBox
    {
        public const int DefaultInnerWidth = 68;

        public static void Top(ConsoleColor borderColor, int innerWidth = DefaultInnerWidth, string prefix = "")
            => VendingMachine.WriteColored($"{prefix}╔{new string('═', innerWidth)}╗\n", borderColor);

        public static void Separator(ConsoleColor borderColor, int innerWidth = DefaultInnerWidth, bool thin = false, string prefix = "")
        {
            char left = thin ? '╟' : '╠';
            char line = thin ? '─' : '═';
            char right = thin ? '╢' : '╣';
            VendingMachine.WriteColored($"{prefix}{left}{new string(line, innerWidth)}{right}\n", borderColor);
        }

        public static void Bottom(ConsoleColor borderColor, int innerWidth = DefaultInnerWidth, string prefix = "")
            => VendingMachine.WriteColored($"{prefix}╚{new string('═', innerWidth)}╝\n", borderColor);

        public static void Row(ConsoleColor borderColor, string text, ConsoleColor? textColor = null, int innerWidth = DefaultInnerWidth, bool center = false, string prefix = "")
            => Row(borderColor, innerWidth, center, prefix, new TextSpan(text, textColor));

        public static void Row(ConsoleColor borderColor, int innerWidth, bool center, string prefix, params TextSpan[] spans)
        {
            int totalLen = spans.Sum(s => s.Text.Length);

            if (totalLen > innerWidth && !center)
            {
                WriteWrappedRow(borderColor, innerWidth, prefix, spans);
                return;
            }

            if (totalLen > innerWidth && center)
            {
                string full = string.Concat(spans.Select(s => s.Text));
                spans = new[] { new TextSpan(full.Substring(0, innerWidth), spans.FirstOrDefault(s => s.Color.HasValue).Color) };
                totalLen = innerWidth;
            }

            if (prefix.Length > 0)
                Console.Write(prefix);

            VendingMachine.WriteColored("║", borderColor);

            int remainingPad = Math.Max(0, innerWidth - totalLen);
            int leftPad = center ? remainingPad / 2 : 0;
            int rightPad = remainingPad - leftPad;

            if (leftPad > 0)
                Console.Write(new string(' ', leftPad));

            foreach (var span in spans)
            {
                if (span.Color.HasValue)
                    VendingMachine.WriteColored(span.Text, span.Color.Value);
                else
                    Console.Write(span.Text);
            }

            if (rightPad > 0)
                Console.Write(new string(' ', rightPad));

            VendingMachine.WriteColored("║\n", borderColor);
        }

        private static void WriteWrappedRow(ConsoleColor borderColor, int innerWidth, string prefix, TextSpan[] spans)
        {
            ConsoleColor? mainColor = spans.FirstOrDefault(s => s.Color.HasValue).Color;
            string fullText = string.Concat(spans.Select(s => s.Text));
            string[] words = fullText.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            string currentLine = " ";
            foreach (string word in words)
            {
                if (word.Length > innerWidth - 4)
                {
                    if (currentLine.Trim().Length > 0)
                    {
                        Row(borderColor, currentLine, mainColor, innerWidth, center: false, prefix: prefix);
                        currentLine = "   ";
                    }

                    int idx = 0;
                    while (idx < word.Length)
                    {
                        int chunkLen = Math.Min(innerWidth - 4, word.Length - idx);
                        Row(borderColor, "   " + word.Substring(idx, chunkLen), mainColor, innerWidth, center: false, prefix: prefix);
                        idx += chunkLen;
                    }
                    continue;
                }

                if (currentLine.Length + word.Length + 1 > innerWidth - 1)
                {
                    Row(borderColor, currentLine, mainColor, innerWidth, center: false, prefix: prefix);
                    currentLine = "   " + word;
                }
                else
                {
                    currentLine += (currentLine.Length > 1 ? " " : "") + word;
                }
            }

            if (currentLine.Trim().Length > 0)
                Row(borderColor, currentLine, mainColor, innerWidth, center: false, prefix: prefix);
        }
    }

    public class VipMember
    {
        public string PhoneNumber { get; set; } = "";
        public string Name { get; set; } = "";
        public int Points { get; set; }
        public int FreeSpins { get; set; }
        public decimal TotalSpent { get; set; }

        public VipMember() { }

        public VipMember(string phoneNumber, string name, int points = 50, int freeSpins = 0)
        {
            PhoneNumber = phoneNumber;
            Name = name;
            Points = points;
            FreeSpins = freeSpins;
        }

        public string GetTierName(decimal goldThreshold, decimal platinumThreshold) =>
            TotalSpent >= platinumThreshold ? "PLATINUM VIP" :
            TotalSpent >= goldThreshold ? "GOLD VIP" :
            "SILVER VIP";
    }

    public class Product
    {
        public int Code { get; set; }
        public string Name { get; set; } = "";
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public bool IsAgeRestricted { get; set; }

        public Product() { }

        public Product(int code, string name, decimal price, int quantity, bool isAgeRestricted = false)
        {
            Code = code;
            Name = name;
            Price = price;
            Quantity = quantity;
            IsAgeRestricted = isAgeRestricted;
        }
    }

    public class MachineSnapshot
    {
        public decimal UserWallet { get; set; }
        public decimal CashBox { get; set; }
        public decimal OperatorTreasuryNet { get; set; }
        public decimal CashRevenue { get; set; }
        public decimal DigitalRevenue { get; set; }
        public decimal CardAccountBalance { get; set; }

        public string PromoCode { get; set; } = "STUDENT20";
        public decimal PromoDiscountRate { get; set; } = 0.20m;

        public int CompletedPurchasesCount { get; set; }
        public int HappyHourOrdersLeft { get; set; }
        public decimal HappyHourDiscountRate { get; set; } = 0.25m;
        public int HappyHourPointsMultiplier { get; set; } = 2;
        public int HappyHourTriggerEveryPurchases { get; set; } = 3;
        public int HappyHourDurationOrders { get; set; } = 2;

        public int PointsPerZlotyEarned { get; set; } = 10;
        public int PointsPerZlotyRedeem { get; set; } = 5000;
        public int FreeSpinCostInPoints { get; set; } = 100000;
        public decimal FreeSpinBaseStake { get; set; } = 5.00m;

        public List<Product> Inventory { get; set; } = new List<Product>();
        public Dictionary<string, VipMember> VipDatabase { get; set; } = new Dictionary<string, VipMember>();
    }

    public abstract class State
    {
        protected VendingMachine _machine;

        protected State(VendingMachine machine)
        {
            _machine = machine;
        }

        public abstract string Name { get; }
        public virtual bool ShowInventoryAndCart => true;
        public virtual ConsoleColor StateColor => ConsoleColor.Yellow;

        public abstract void PrintMenu();
        public abstract bool HandleInput(string choice);

        public virtual void InsertMoney(decimal amount) => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void SelectProductByCode(int code) => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void RemoveProductByCode(int code) => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void ApplyPromoCode(string code) => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void PayWithCash() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void PayWithCard() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void PayWithBlik() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void PayWithVipPoints() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void OpenRoulette() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void OpenSlotMachine() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void OpenBlackjack() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void VerifyAgeByPesel(string pesel) => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void VerifyAgeByBank() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void Dispense() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void ConfirmDeposit() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void WithdrawFromAccount(decimal amount) => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void SendReceipt(string phoneNumber) => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void SkipReceipt() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void Cancel() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void EnterMaintenance(string pin) => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void ExitMaintenance() => _machine.SetMessage("Operacja niedostępna w tym stanie.", MessageType.Warning);
        public virtual void Restock(int code, int quantity) => _machine.SetMessage("Brak dostępu – wymagany tryb serwisowy.", MessageType.Error);
        public virtual void AddProduct(string productName, decimal price, int quantity, bool isAgeRestricted) => _machine.SetMessage("Brak dostępu – wymagany tryb serwisowy.", MessageType.Error);
        public virtual void CollectRevenue() => _machine.SetMessage("Brak dostępu – wymagany tryb serwisowy.", MessageType.Error);
    }

    public class VendingMachine
    {
        private State _state;
        public const string SaveFilePath = "stan_automatu.json";

        // KONFIGURACJA FINANSOWA I BEZPIECZEŃSTWA
        public decimal UserWallet { get; set; } = 500.00m;
        public decimal CurrentBalance { get; set; }
        public bool UnlimitedCashBox { get; } = true;
        public decimal DefaultCashBoxFloat { get; } = 200.00m;
        public decimal CashBox { get; set; } = 200.00m;
        public decimal OperatorTreasuryNet { get; set; }

        public decimal CashRevenue { get; set; }
        public decimal DigitalRevenue { get; set; }
        public decimal CardAccountBalance { get; set; } = 5000.00m;

        public string CardPin { get; } = "4321";
        public string ServicePin { get; } = "1234";
        public int LegalAgeLimit { get; } = 18;
        public int PeselLength { get; } = 11;
        public int PhoneDigitsLength { get; } = 9;
        public int BlikCodeLength { get; } = 6;

        // KONFIGURACJA KODÓW RABATOWYCH (DYNAMICZNA)
        public string PromoCode { get; set; } = "STUDENT20";
        public decimal PromoDiscountRate { get; set; } = 0.20m;
        public int PromoDiscountPercent => (int)Math.Round(PromoDiscountRate * 100m);
        public bool IsDiscountApplied { get; set; }

        // KONFIGURACJA HAPPY HOURS (DYNAMICZNA)
        public int CompletedPurchasesCount { get; private set; }
        public int HappyHourOrdersLeft { get; private set; }
        public bool IsHappyHourActive => HappyHourOrdersLeft > 0;
        public decimal HappyHourDiscountRate { get; set; } = 0.25m;
        public int HappyHourDiscountPercent => (int)Math.Round(HappyHourDiscountRate * 100m);
        public int HappyHourPointsMultiplier { get; set; } = 2;
        public int HappyHourTriggerEveryPurchases { get; set; } = 3;
        public int HappyHourDurationOrders { get; set; } = 2;

        // KONFIGURACJA KLUBU VIP (DYNAMICZNA)
        public Dictionary<string, VipMember> VipDatabase { get; } = new Dictionary<string, VipMember>();
        public VipMember? ActiveVip { get; set; }
        public string TestVipPhone { get; } = "500600700";
        public int PointsPerZlotyEarned { get; set; } = 10;
        public int PointsPerZlotyRedeem { get; set; } = 5000;
        public int FreeSpinCostInPoints { get; set; } = 100000;
        public decimal FreeSpinBaseStake { get; set; } = 5.00m;
        public int VipWelcomeBonusPoints { get; set; } = 50;
        public int VipWelcomeBonusSpins { get; set; } = 1;
        public decimal GoldVipThreshold { get; set; } = 500m;
        public decimal PlatinumVipThreshold { get; set; } = 2000m;

        // STATUS SESJI I KYC
        public bool IsAgeVerified { get; set; }
        public string VerifiedCustomerInfo { get; set; } = "";
        public bool IsCardHolderAdult { get; set; } = true;
        public PendingGameAfterKyc PendingGame { get; set; } = PendingGameAfterKyc.None;

        public PaymentMethod ActivePaymentMethod { get; set; } = PaymentMethod.None;
        public PaymentMethod CasinoPaymentMethod { get; set; } = PaymentMethod.Cash;

        public string LastMessage { get; private set; } = "";
        public MessageType LastMessageType { get; private set; } = MessageType.Info;
        public string LastTransactionSummary { get; set; } = "";

        public List<Product> Inventory { get; } = new List<Product>();
        public Dictionary<int, int> Cart { get; } = new Dictionary<int, int>();

        public VendingMachine()
        {
            InitializeDefaults();
            bool loadedFromFile = LoadState();
            _state = new ReadyState(this);

            string initNote = loadedFromFile ? $" (wczytano pamięć z {SaveFilePath})" : "";
            SetMessage($"Wpisz numer napoju (1–{Inventory.Count}), zaloguj VIP [V] lub wrzuć gotówkę [G]{initNote}.", MessageType.Info);
        }

        private void InitializeDefaults()
        {
            UserWallet = 500.00m;
            CurrentBalance = 0m;
            CashBox = DefaultCashBoxFloat;
            OperatorTreasuryNet = 0m;
            CashRevenue = 0m;
            DigitalRevenue = 0m;
            CardAccountBalance = 5000.00m;

            PromoCode = "STUDENT20";
            PromoDiscountRate = 0.20m;

            CompletedPurchasesCount = 0;
            HappyHourOrdersLeft = 0;
            HappyHourDiscountRate = 0.25m;
            HappyHourPointsMultiplier = 2;
            HappyHourTriggerEveryPurchases = 3;
            HappyHourDurationOrders = 2;

            PointsPerZlotyEarned = 10;
            PointsPerZlotyRedeem = 5000;
            FreeSpinCostInPoints = 100000;
            FreeSpinBaseStake = 5.00m;

            ActiveVip = null;
            ResetSession();

            Inventory.Clear();
            Inventory.Add(new Product(1, "Cola", 5.00m, 4));
            Inventory.Add(new Product(2, "Woda", 3.00m, 5));
            Inventory.Add(new Product(3, "Sok", 4.50m, 3));
            Inventory.Add(new Product(4, "Energetyk", 6.50m, 3, isAgeRestricted: true));

            VipDatabase.Clear();
            VipDatabase[TestVipPhone] = new VipMember(TestVipPhone, "Jan", points: 120, freeSpins: 1);
        }

        public void SaveState()
        {
            try
            {
                var snapshot = new MachineSnapshot
                {
                    UserWallet = UserWallet + CurrentBalance,
                    CashBox = CashBox,
                    OperatorTreasuryNet = OperatorTreasuryNet,
                    CashRevenue = CashRevenue,
                    DigitalRevenue = DigitalRevenue,
                    CardAccountBalance = CardAccountBalance,
                    PromoCode = PromoCode,
                    PromoDiscountRate = PromoDiscountRate,
                    CompletedPurchasesCount = CompletedPurchasesCount,
                    HappyHourOrdersLeft = HappyHourOrdersLeft,
                    HappyHourDiscountRate = HappyHourDiscountRate,
                    HappyHourPointsMultiplier = HappyHourPointsMultiplier,
                    HappyHourTriggerEveryPurchases = HappyHourTriggerEveryPurchases,
                    HappyHourDurationOrders = HappyHourDurationOrders,
                    PointsPerZlotyEarned = PointsPerZlotyEarned,
                    PointsPerZlotyRedeem = PointsPerZlotyRedeem,
                    FreeSpinCostInPoints = FreeSpinCostInPoints,
                    FreeSpinBaseStake = FreeSpinBaseStake,
                    Inventory = Inventory,
                    VipDatabase = VipDatabase
                };

                var options = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(SaveFilePath, JsonSerializer.Serialize(snapshot, options));
            }
            catch
            {
            }
        }

        public bool LoadState()
        {
            try
            {
                if (!File.Exists(SaveFilePath))
                    return false;

                string json = File.ReadAllText(SaveFilePath);
                var snapshot = JsonSerializer.Deserialize<MachineSnapshot>(json);
                if (snapshot == null)
                    return false;

                UserWallet = snapshot.UserWallet;
                CashBox = snapshot.CashBox;
                OperatorTreasuryNet = snapshot.OperatorTreasuryNet;
                CashRevenue = snapshot.CashRevenue;
                DigitalRevenue = snapshot.DigitalRevenue;
                CardAccountBalance = snapshot.CardAccountBalance;
                PromoCode = snapshot.PromoCode;
                PromoDiscountRate = snapshot.PromoDiscountRate;
                CompletedPurchasesCount = snapshot.CompletedPurchasesCount;
                HappyHourOrdersLeft = snapshot.HappyHourOrdersLeft;
                HappyHourDiscountRate = snapshot.HappyHourDiscountRate;
                HappyHourPointsMultiplier = snapshot.HappyHourPointsMultiplier;
                HappyHourTriggerEveryPurchases = snapshot.HappyHourTriggerEveryPurchases;
                HappyHourDurationOrders = snapshot.HappyHourDurationOrders;
                PointsPerZlotyEarned = snapshot.PointsPerZlotyEarned;
                PointsPerZlotyRedeem = snapshot.PointsPerZlotyRedeem;
                FreeSpinCostInPoints = snapshot.FreeSpinCostInPoints;
                FreeSpinBaseStake = snapshot.FreeSpinBaseStake;

                if (snapshot.Inventory.Count > 0)
                {
                    Inventory.Clear();
                    Inventory.AddRange(snapshot.Inventory);
                }

                if (snapshot.VipDatabase.Count > 0)
                {
                    VipDatabase.Clear();
                    foreach (var kv in snapshot.VipDatabase)
                        VipDatabase[kv.Key] = kv.Value;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public void FactoryReset()
        {
            if (File.Exists(SaveFilePath))
                File.Delete(SaveFilePath);

            InitializeDefaults();
            SaveState();
        }

        public string CurrentStateName => _state.Name;

        public void ChangeState(State newState) => _state = newState;

        public void SetMessage(string message, MessageType type = MessageType.Info)
        {
            LastMessage = message;
            LastMessageType = type;
        }

        public void ActivateHappyHour(int? ordersCount = null)
        {
            HappyHourOrdersLeft = ordersCount ?? HappyHourDurationOrders;
            SaveState();
        }

        public string RegisterCompletedPurchase()
        {
            CompletedPurchasesCount++;

            if (IsHappyHourActive)
            {
                HappyHourOrdersLeft--;
                if (HappyHourOrdersLeft == 0)
                    return " [Koniec promocyjnego okna Happy Hour]";
                return $" [Happy Hour aktywne jeszcze na {HappyHourOrdersLeft} zakup!]";
            }

            if (HappyHourTriggerEveryPurchases > 0 && CompletedPurchasesCount % HappyHourTriggerEveryPurchases == 0)
            {
                ActivateHappyHour();
                return $" ★ ODBLOKOWANO HAPPY HOUR (-{HappyHourDiscountPercent}% + x{HappyHourPointsMultiplier} pkt VIP na kolejne {HappyHourOrdersLeft} zakupy)!";
            }

            return "";
        }

        public int GetCartPointsCost()
        {
            return (int)Math.Ceiling(GetCartTotal() * PointsPerZlotyRedeem);
        }

        public int CalculateEarnedPoints(decimal amountPaid)
        {
            if (ActiveVip == null || amountPaid <= 0)
                return 0;

            int multiplier = IsHappyHourActive ? HappyHourPointsMultiplier : 1;
            return (int)Math.Floor(amountPaid * PointsPerZlotyEarned * multiplier);
        }

        public void WithdrawFromCashBox(decimal amount)
        {
            if (amount <= 0) return;

            if (CashBox < amount && UnlimitedCashBox)
            {
                decimal neededFromAccount = amount - CashBox;
                OperatorTreasuryNet -= neededFromAccount;
                CashBox += neededFromAccount;
            }

            CashBox -= amount;
        }

        public void DepositToCashBox(decimal amount)
        {
            if (amount <= 0) return;
            CashBox += amount;
        }

        public decimal GetAvailableCasinoFunds()
        {
            return CasinoPaymentMethod switch
            {
                PaymentMethod.Cash => CurrentBalance,
                PaymentMethod.Card => CardAccountBalance,
                PaymentMethod.Blik => decimal.MaxValue,
                _ => CurrentBalance
            };
        }

        public bool AuthorizeCardPin(decimal amount)
        {
            Console.Write($" [KARTA {amount:0.00} zł] Podaj {CardPin.Length}-cyfrowy PIN karty: ");
            string pin = (Console.ReadLine() ?? "").Trim();
            if (pin != CardPin)
            {
                SetMessage("Błędny kod PIN karty! Transakcja odrzucona.", MessageType.Error);
                return false;
            }
            return true;
        }

        public bool AuthorizeBlikCode(decimal amount)
        {
            Console.Write($" [BLIK {amount:0.00} zł] Podaj {BlikCodeLength}-cyfrowy kod BLIK (dowolne konto): ");
            string code = (Console.ReadLine() ?? "").Trim();
            if (code.Length != BlikCodeLength || !code.All(char.IsDigit))
            {
                SetMessage($"Nieprawidłowy kod BLIK (wymagane dokładnie {BlikCodeLength} cyfr). Transakcja anulowana.", MessageType.Error);
                return false;
            }
            return true;
        }

        public bool AuthorizeCasinoStake(decimal stake, out string methodLabel)
        {
            methodLabel = "GOTÓWKA";

            if (stake <= 0)
            {
                SetMessage("Brak środków do postawienia zakładu.", MessageType.Error);
                return false;
            }

            if (CasinoPaymentMethod == PaymentMethod.Cash)
            {
                methodLabel = "GOTÓWKA";
                if (stake > CurrentBalance)
                {
                    SetMessage($"Za mało wrzuconej gotówki w automacie (masz: {CurrentBalance:0.00} zł). Dorzuć [G] lub zmień metodę [M].", MessageType.Error);
                    return false;
                }

                CurrentBalance -= stake;
                DepositToCashBox(stake);
                SaveState();
                return true;
            }

            if (CasinoPaymentMethod == PaymentMethod.Card)
            {
                methodLabel = "KARTA";
                if (stake > CardAccountBalance)
                {
                    SetMessage($"Brak środków na koncie karty (saldo: {CardAccountBalance:0.00} zł).", MessageType.Error);
                    return false;
                }

                if (!AuthorizeCardPin(stake))
                    return false;

                CardAccountBalance -= stake;
                OperatorTreasuryNet += stake;
                SaveState();
                return true;
            }

            if (CasinoPaymentMethod == PaymentMethod.Blik)
            {
                methodLabel = "BLIK";
                if (!AuthorizeBlikCode(stake))
                    return false;

                OperatorTreasuryNet += stake;
                SaveState();
                return true;
            }

            return false;
        }

        public void CreditCasinoWinnings(decimal payout)
        {
            if (payout <= 0) return;

            if (CasinoPaymentMethod == PaymentMethod.Cash)
            {
                WithdrawFromCashBox(payout);
                CurrentBalance += payout;
            }
            else
            {
                OperatorTreasuryNet -= payout;
                CardAccountBalance += payout;
            }

            SaveState();
        }

        public static void ClearScreenFull()
        {
            Console.Clear();
            if (!Console.IsOutputRedirected)
            {
                Console.Write("\x1b[3J");
                Console.SetCursorPosition(0, 0);
            }
        }

        public static int ReserveConsoleBlock(int lineCount)
        {
            for (int i = 0; i < lineCount; i++)
                Console.WriteLine();

            return Math.Max(0, Console.CursorTop - lineCount);
        }

        public static void WaitForKeyPress()
        {
            while (Console.KeyAvailable)
                Console.ReadKey(intercept: true);

            WriteColored("   [ Naciśnij dowolny klawisz, aby kontynuować... ]", ConsoleColor.DarkGray);
            Console.ReadKey(intercept: true);
        }

        public static void ShowCasinoResultBanner(decimal stake, decimal multiplier, decimal payout, string detail, bool isAllIn, decimal remainingFunds, bool isPush = false)
        {
            Console.WriteLine();
            const string indent = "   ";

            if (isPush)
            {
                string title = "= =  R E M I S  ( P U S H )  = =";
                string line2 = detail;
                string line3 = $"ZWROT STAWKI: {payout:0.00} zł";
                int boxWidth = Math.Max(58, new[] { title.Length, line2.Length, line3.Length }.Max() + 4);

                ConsoleBox.Top(ConsoleColor.Yellow, boxWidth, indent);
                ConsoleBox.Row(ConsoleColor.Yellow, title, ConsoleColor.Yellow, boxWidth, center: true, prefix: indent);
                ConsoleBox.Row(ConsoleColor.Yellow, line2, ConsoleColor.White, boxWidth, center: true, prefix: indent);
                ConsoleBox.Row(ConsoleColor.Yellow, line3, ConsoleColor.Cyan, boxWidth, center: true, prefix: indent);
                ConsoleBox.Bottom(ConsoleColor.Yellow, boxWidth, indent);
            }
            else if (multiplier > 0m)
            {
                string tierTitle;
                ConsoleColor borderColor;
                ConsoleColor textColor;
                int flashes;

                if (multiplier >= 25m)
                {
                    tierTitle = "* * *  LEGENDARY JACKPOT!  * * *";
                    borderColor = ConsoleColor.Red;
                    textColor = ConsoleColor.Yellow;
                    flashes = 4;
                }
                else if (multiplier >= 14m)
                {
                    tierTitle = "+ +  M E G A   W I N ! !  + +";
                    borderColor = ConsoleColor.Magenta;
                    textColor = ConsoleColor.Yellow;
                    flashes = 3;
                }
                else if (multiplier >= 5m)
                {
                    tierTitle = "*  B I G   W I N !  *";
                    borderColor = ConsoleColor.Yellow;
                    textColor = ConsoleColor.Green;
                    flashes = 2;
                }
                else
                {
                    tierTitle = "V  W Y G R A N A !  V";
                    borderColor = ConsoleColor.Green;
                    textColor = ConsoleColor.White;
                    flashes = 1;
                }

                string line2 = $"{detail}  (mnożnik x{multiplier:0.##})";
                string line3 = $"WYGRANA: +{payout:0.00} zł";
                int boxWidth = Math.Max(58, new[] { tierTitle.Length, line2.Length, line3.Length }.Max() + 4);

                int top = ReserveConsoleBlock(5);
                for (int i = 0; i < flashes; i++)
                {
                    ConsoleColor activeBorder = (i % 2 == 0) ? borderColor : ConsoleColor.Yellow;
                    Console.SetCursorPosition(0, top);
                    ConsoleBox.Top(activeBorder, boxWidth, indent);
                    ConsoleBox.Row(activeBorder, tierTitle, textColor, boxWidth, center: true, prefix: indent);
                    ConsoleBox.Row(activeBorder, line2, ConsoleColor.White, boxWidth, center: true, prefix: indent);
                    ConsoleBox.Row(activeBorder, line3, ConsoleColor.Green, boxWidth, center: true, prefix: indent);
                    ConsoleBox.Bottom(activeBorder, boxWidth, indent);

                    if (i < flashes - 1)
                        Thread.Sleep(180);
                }
            }
            else
            {
                bool wipedOut = isAllIn || remainingFunds <= 0m;
                string lossTitle = wipedOut
                    ? "X X  B A N K R U T  -  W Y C Z Y S Z C Z O N O   S A L D O  X X"
                    : "X  P R Z E G R A N A  -  T Y M   R A Z E M   P U D L O  X";

                string subInfo = wipedOut
                    ? "Postawiłeś wszystko i straciłeś postawioną pulę!"
                    : $"{detail}  |  Spróbuj ponownie!";

                string lossLine = $"STRATA: -{stake:0.00} zł";
                int boxWidth = Math.Max(58, new[] { lossTitle.Length, subInfo.Length, lossLine.Length }.Max() + 4);

                ConsoleBox.Top(ConsoleColor.DarkRed, boxWidth, indent);
                ConsoleBox.Row(ConsoleColor.DarkRed, lossTitle, ConsoleColor.Red, boxWidth, center: true, prefix: indent);
                ConsoleBox.Row(ConsoleColor.DarkRed, subInfo, ConsoleColor.Gray, boxWidth, center: true, prefix: indent);
                ConsoleBox.Row(ConsoleColor.DarkRed, lossLine, ConsoleColor.Red, boxWidth, center: true, prefix: indent);
                ConsoleBox.Bottom(ConsoleColor.DarkRed, boxWidth, indent);
            }

            Console.WriteLine();
            WaitForKeyPress();
        }

        public bool HasAnyStock() => Inventory.Any(p => p.Quantity > 0);
        public Product? GetProduct(int code) => Inventory.FirstOrDefault(p => p.Code == code);

        public bool CartRequiresAgeVerification()
        {
            return Cart.Any(item =>
            {
                var prod = GetProduct(item.Key);
                return prod != null && prod.IsAgeRestricted;
            });
        }

        public decimal GetCartSubtotal()
        {
            decimal sum = 0;
            foreach (var item in Cart)
            {
                var prod = GetProduct(item.Key);
                if (prod != null)
                    sum += prod.Price * item.Value;
            }
            return sum;
        }

        public decimal GetCartTotal()
        {
            decimal amount = GetCartSubtotal();
            if (IsHappyHourActive)
                amount *= (1m - HappyHourDiscountRate);
            if (IsDiscountApplied)
                amount *= (1m - PromoDiscountRate);
            return Math.Round(amount, 2);
        }

        public void ResetSession()
        {
            Cart.Clear();
            IsDiscountApplied = false;
            IsAgeVerified = false;
            VerifiedCustomerInfo = "";
            PendingGame = PendingGameAfterKyc.None;
            ActivePaymentMethod = PaymentMethod.None;
        }

        public void PrintMenu() => _state.PrintMenu();
        public bool HandleInput(string choice) => _state.HandleInput(choice);

        public void InsertMoney(decimal amount) => _state.InsertMoney(amount);
        public void SelectProductByCode(int code) => _state.SelectProductByCode(code);
        public void RemoveProductByCode(int code) => _state.RemoveProductByCode(code);
        public void ApplyPromoCode(string code) => _state.ApplyPromoCode(code);
        public void PayWithCash() => _state.PayWithCash();
        public void PayWithCard() => _state.PayWithCard();
        public void PayWithBlik() => _state.PayWithBlik();
        public void PayWithVipPoints() => _state.PayWithVipPoints();
        public void OpenRoulette() => _state.OpenRoulette();
        public void OpenSlotMachine() => _state.OpenSlotMachine();
        public void OpenBlackjack() => _state.OpenBlackjack();
        public void VerifyAgeByPesel(string pesel) => _state.VerifyAgeByPesel(pesel);
        public void VerifyAgeByBank() => _state.VerifyAgeByBank();
        public void Dispense() => _state.Dispense();
        public void ConfirmDeposit() => _state.ConfirmDeposit();
        public void WithdrawFromAccount(decimal amount) => _state.WithdrawFromAccount(amount);
        public void SendReceipt(string phoneNumber) => _state.SendReceipt(phoneNumber);
        public void SkipReceipt() => _state.SkipReceipt();
        public void Cancel() => _state.Cancel();
        public void EnterMaintenance(string pin) => _state.EnterMaintenance(pin);
        public void ExitMaintenance() => _state.ExitMaintenance();
        public void Restock(int code, int quantity) => _state.Restock(code, quantity);
        public void AddProduct(string productName, decimal price, int quantity, bool isAgeRestricted) => _state.AddProduct(productName, price, quantity, isAgeRestricted);
        public void CollectRevenue() => _state.CollectRevenue();

        public static void WriteColored(string text, ConsoleColor color, bool newLine = false)
        {
            var prev = Console.ForegroundColor;
            Console.ForegroundColor = color;
            if (newLine) Console.WriteLine(text);
            else Console.Write(text);
            Console.ForegroundColor = prev;
        }

        public void RenderScreen()
        {
            ClearScreenFull();
            const int W = ConsoleBox.DefaultInnerWidth;

            ConsoleBox.Top(ConsoleColor.Cyan, W);
            ConsoleBox.Row(ConsoleColor.Cyan, "AUTOMAT SAMOOBSŁUGOWY • KARTA / BLIK / BANKOMAT / VIP / 777 / 21", ConsoleColor.Cyan, W, center: true);
            ConsoleBox.Separator(ConsoleColor.Cyan, W);

            ConsoleBox.Row(ConsoleColor.Cyan, W, false, "",
                new TextSpan(" Tryb: "),
                new TextSpan(CurrentStateName, _state.StateColor));

            ConsoleBox.Row(ConsoleColor.Cyan, W, false, "",
                new TextSpan($" Portfel: {UserWallet:0.00} zł  │  Wrzucono do automatu: "),
                new TextSpan($"{CurrentBalance:0.00} zł", CurrentBalance > 0 ? ConsoleColor.Green : ConsoleColor.Gray));

            ConsoleBox.Row(ConsoleColor.Cyan, W, false, "",
                new TextSpan(" Kasetka: "),
                new TextSpan("BEZ LIMITU (∞)", ConsoleColor.Green),
                new TextSpan($"  │  Konto bankowe: {CardAccountBalance:0.00} zł (PIN: {CardPin})"));

            if (ActiveVip != null)
            {
                string tier = ActiveVip.GetTierName(GoldVipThreshold, PlatinumVipThreshold);
                ConsoleBox.Row(ConsoleColor.Cyan,
                    $" ★ {tier}: {ActiveVip.Name} ({ActiveVip.PhoneNumber}) | {ActiveVip.Points} pkt | Free Spiny: {ActiveVip.FreeSpins}",
                    ConsoleColor.Yellow, W);
            }
            else
            {
                ConsoleBox.Row(ConsoleColor.Cyan,
                    $" ☆ Klub VIP: Niezalogowany (testowy tel: {TestVipPhone} lub [V] • {PointsPerZlotyEarned} pkt/zł)",
                    ConsoleColor.DarkGray, W);
            }

            if (IsHappyHourActive)
            {
                ConsoleBox.Row(ConsoleColor.Cyan,
                    $" ⚡ HAPPY HOUR AKTYWNE! -{HappyHourDiscountPercent}% na napoje + x{HappyHourPointsMultiplier} pkt VIP (pozostało zakupów: {HappyHourOrdersLeft})",
                    ConsoleColor.Green, W);
            }

            if (IsAgeVerified)
            {
                ConsoleBox.Row(ConsoleColor.Cyan, W, false, "",
                    new TextSpan(" Weryfikacja wieku: "),
                    new TextSpan($"✔ {VerifiedCustomerInfo}", ConsoleColor.Green));
            }

            if (_state.ShowInventoryAndCart)
            {
                ConsoleBox.Separator(ConsoleColor.Cyan, W);
                ConsoleBox.Row(ConsoleColor.Cyan, "  NR   PRODUKT                   WIEK       CENA        DOSTĘPNE", ConsoleColor.DarkCyan, W);
                ConsoleBox.Separator(ConsoleColor.Cyan, W, thin: true);

                foreach (var p in Inventory)
                {
                    string displayName = p.Name.Length > 23 ? p.Name.Substring(0, 20) + "..." : p.Name;
                    decimal effectivePrice = IsHappyHourActive ? Math.Round(p.Price * (1m - HappyHourDiscountRate), 2) : p.Price;

                    ConsoleBox.Row(ConsoleColor.Cyan, W, false, "",
                        new TextSpan("  "),
                        new TextSpan($"[{p.Code}]", ConsoleColor.Yellow),
                        new TextSpan($"  {displayName,-23}"),
                        p.IsAgeRestricted
                            ? new TextSpan($" [{LegalAgeLimit}+]   ", ConsoleColor.Red)
                            : new TextSpan("  ---    ", ConsoleColor.DarkGray),
                        IsHappyHourActive
                            ? new TextSpan($" {effectivePrice,6:0.00} zł*   ", ConsoleColor.Green)
                            : new TextSpan($" {p.Price,6:0.00} zł    "),
                        p.Quantity > 0
                            ? new TextSpan($"{p.Quantity,2} szt.", ConsoleColor.Green)
                            : new TextSpan("BRAK", ConsoleColor.Red));
                }

                ConsoleBox.Separator(ConsoleColor.Cyan, W);
                if (Cart.Count > 0)
                {
                    ConsoleBox.Row(ConsoleColor.Cyan, " TWÓJ KOSZYK:", ConsoleColor.Yellow, W);
                    foreach (var item in Cart)
                    {
                        var p = GetProduct(item.Key);
                        if (p != null)
                        {
                            decimal lineTotal = p.Price * item.Value;
                            string leftPart = $"   • [{p.Code}] {p.Name} x{item.Value} ({p.Price:0.00} zł/szt.)";
                            if (leftPart.Length > 49)
                                leftPart = leftPart.Substring(0, 46) + "...";

                            ConsoleBox.Row(ConsoleColor.Cyan, $"{leftPart,-50} = {lineTotal,7:0.00} zł", null, W);
                        }
                    }

                    decimal total = GetCartTotal();
                    int ptsCost = GetCartPointsCost();
                    var activePromos = new List<string>();
                    if (IsHappyHourActive) activePromos.Add($"Happy Hour -{HappyHourDiscountPercent}%");
                    if (IsDiscountApplied) activePromos.Add($"kod -{PromoDiscountPercent}%");
                    string promoInfo = activePromos.Count > 0 ? $" ({string.Join(" + ", activePromos)})" : "";

                    ConsoleBox.Row(ConsoleColor.Cyan,
                        $" RAZEM: {total:0.00} zł{promoInfo}  │  Lub za punkty VIP: {ptsCost} pkt",
                        ConsoleColor.Green, W);
                }
                else
                {
                    int toHappyHour = HappyHourTriggerEveryPurchases > 0
                        ? HappyHourTriggerEveryPurchases - (CompletedPurchasesCount % HappyHourTriggerEveryPurchases)
                        : 0;
                    string hhHint = IsHappyHourActive
                        ? $"aktywna zniżka -{HappyHourDiscountPercent}% na wszystko!"
                        : $"do Happy Hour (-{HappyHourDiscountPercent}%) brakuje {toHappyHour} zakup(ów)";
                    ConsoleBox.Row(ConsoleColor.Cyan, $" KOSZYK: (pusty — wpisz 1–{Inventory.Count} | {hhHint})", ConsoleColor.DarkGray, W);
                }
            }

            ConsoleBox.Separator(ConsoleColor.Cyan, W);

            ConsoleColor msgColor = LastMessageType switch
            {
                MessageType.Success => ConsoleColor.Green,
                MessageType.Warning => ConsoleColor.Yellow,
                MessageType.Error => ConsoleColor.Red,
                _ => ConsoleColor.White
            };

            string icon = LastMessageType switch
            {
                MessageType.Success => "✔ ",
                MessageType.Warning => "! ",
                MessageType.Error => "✖ ",
                _ => "› "
            };

            ConsoleBox.Row(ConsoleColor.Cyan, $" {icon}{LastMessage}", msgColor, W);
            ConsoleBox.Bottom(ConsoleColor.Cyan, W);

            PrintMenu();
            WriteColored("\n Wybór > ", ConsoleColor.Cyan);
        }
    }

    public class ReadyState : State
    {
        public ReadyState(VendingMachine machine) : base(machine) { }

        public override string Name =>
            _machine.Cart.Count > 0 ? "Kompletowanie zamówienia"
            : _machine.CurrentBalance > 0 ? "Gotówka w automacie — wybierz napój lub grę"
            : "Gotowy do pracy";

        public override void PrintMenu()
        {
            bool hasCart = _machine.Cart.Count > 0;
            bool hasMoney = _machine.CurrentBalance > 0;
            decimal total = _machine.GetCartTotal();

            VendingMachine.WriteColored(" ZAKUPY:\n", ConsoleColor.Yellow);
            Console.WriteLine($"   [1-{_machine.Inventory.Count}] Dodaj napój do koszyka");

            if (hasCart)
            {
                Console.WriteLine("   [U]   Usuń napój z koszyka");
                if (!_machine.IsDiscountApplied)
                    Console.WriteLine($"   [R]   Wpisz kod rabatowy ({_machine.PromoCode} = -{_machine.PromoDiscountPercent}%)");
            }

            VendingMachine.WriteColored(" PŁATNOŚĆ:\n", ConsoleColor.Yellow);
            Console.WriteLine("   [G]   Wrzuć gotówkę z portfela");

            if (hasCart)
            {
                if (hasMoney && _machine.CurrentBalance >= total)
                {
                    VendingMachine.WriteColored($"   [K]   ZAPŁAĆ WRZUCONĄ GOTÓWKĄ ({total:0.00} zł) I ODBIERZ\n", ConsoleColor.Green);
                }
                else if (hasMoney)
                {
                    VendingMachine.WriteColored($"   [K]   Zapłać gotówką (brakuje jeszcze {total - _machine.CurrentBalance:0.00} zł)\n", ConsoleColor.DarkYellow);
                }

                if (!hasMoney)
                {
                    Console.WriteLine($"   [T]   Zapłać kartą + PIN ({total:0.00} zł)");
                    Console.WriteLine($"   [B]   Zapłać kodem BLIK ({total:0.00} zł)");
                }

                if (_machine.ActiveVip != null)
                {
                    int ptsCost = _machine.GetCartPointsCost();
                    if (_machine.ActiveVip.Points >= ptsCost)
                        VendingMachine.WriteColored($"   [D]   ODBIERZ ZA PUNKTY VIP ({ptsCost} pkt — masz {_machine.ActiveVip.Points} pkt)\n", ConsoleColor.Yellow);
                    else
                        Console.WriteLine($"   [D]   Zapłać punktami VIP (brakuje {ptsCost - _machine.ActiveVip.Points} pkt)");
                }
            }

            VendingMachine.WriteColored($" STREFA GIER {_machine.LegalAgeLimit}+ (Gotówka / Karta+PIN / BLIK / Free Spiny VIP):\n", ConsoleColor.Magenta);
            VendingMachine.WriteColored($"   [L]   Ruletka {_machine.LegalAgeLimit}+ (europejska 0–36, wygrana do x36)\n", ConsoleColor.Green);
            VendingMachine.WriteColored($"   [J]   Jednoręki bandyta {_machine.LegalAgeLimit}+ (3 bębny, JACKPOT 777 x50 + Free Spiny)\n", ConsoleColor.Green);
            VendingMachine.WriteColored($"   [H]   Blackjack 21 {_machine.LegalAgeLimit}+ (gra przeciwko krupierowi, BJ x2.5)\n", ConsoleColor.Green);

            VendingMachine.WriteColored(" KLUB VIP I INNE USŁUGI:\n", ConsoleColor.DarkGray);
            if (_machine.ActiveVip == null)
                VendingMachine.WriteColored($"   [V]   Klub VIP — Zaloguj się / Zarejestruj numer (+{_machine.PointsPerZlotyEarned} pkt za 1 zł)\n", ConsoleColor.Yellow);
            else
                VendingMachine.WriteColored($"   [V]   Panel VIP ({_machine.ActiveVip.Name} — wymiana {_machine.FreeSpinCostInPoints} pkt na Free Spin / wyloguj)\n", ConsoleColor.Yellow);

            if (!hasMoney)
            {
                Console.WriteLine("   [W]   Wpłatomat / Bankomat (karta)");
            }
            if (hasCart || hasMoney)
            {
                string cancelLabel = hasMoney
                    ? $"Anuluj i odbierz wrzucone {_machine.CurrentBalance:0.00} zł"
                    : "Wyczyść koszyk";
                VendingMachine.WriteColored($"   [A]   {cancelLabel}\n", ConsoleColor.Red);
            }
            Console.WriteLine("   [S]   Tryb serwisowy    [X] Awaria (test)    [0] Wyjdź i zapisz");
        }

        public override bool HandleInput(string choice)
        {
            string input = choice.Trim().ToUpperInvariant();

            if (int.TryParse(input, out int code) && code >= 1)
            {
                SelectProductByCode(code);
                return true;
            }

            switch (input)
            {
                case "V":
                    _machine.SetMessage($"Panel Klubu VIP — zbieraj {_machine.PointsPerZlotyEarned} pkt za 1 zł i odbieraj darmowe napoje lub Free Spiny.", MessageType.Info);
                    _machine.ChangeState(new VipPortalState(_machine));
                    return true;

                case "D":
                    PayWithVipPoints();
                    return true;

                case "U":
                    if (_machine.Cart.Count == 0)
                    {
                        _machine.SetMessage("Koszyk jest pusty.", MessageType.Warning);
                        return true;
                    }
                    Console.Write(" Podaj numer napoju do usunięcia: ");
                    if (int.TryParse(Console.ReadLine(), out int remCode))
                        RemoveProductByCode(remCode);
                    else
                        _machine.SetMessage("Nieprawidłowy numer.", MessageType.Error);
                    return true;

                case "R":
                    Console.Write(" Kod rabatowy: ");
                    ApplyPromoCode(Console.ReadLine() ?? "");
                    return true;

                case "G":
                    Console.Write($" Ile gotówki wrzucasz z portfela (masz {_machine.UserWallet:0.00} zł): ");
                    if (decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out decimal amount))
                        InsertMoney(amount);
                    else
                        _machine.SetMessage("Nieprawidłowa kwota.", MessageType.Error);
                    return true;

                case "K":
                    PayWithCash();
                    return true;

                case "T":
                    PayWithCard();
                    return true;

                case "B":
                    PayWithBlik();
                    return true;

                case "L":
                    OpenRoulette();
                    return true;

                case "J":
                    OpenSlotMachine();
                    return true;

                case "H":
                    OpenBlackjack();
                    return true;

                case "W":
                    if (_machine.CurrentBalance > 0)
                    {
                        _machine.SetMessage("Najpierw odbierz wrzuconą gotówkę [A], zanim użyjesz bankomatu.", MessageType.Warning);
                        return true;
                    }
                    _machine.ActivePaymentMethod = PaymentMethod.Card;
                    _machine.SetMessage("Włożono kartę. Wybierz wpłatę na konto lub wypłatę gotówki.", MessageType.Info);
                    _machine.ChangeState(new AtmCardState(_machine));
                    return true;

                case "A":
                    Cancel();
                    return true;

                case "S":
                    if (_machine.CurrentBalance > 0)
                    {
                        _machine.SetMessage("Najpierw zwróć wrzuconą gotówkę [A] przed wejściem do serwisu.", MessageType.Warning);
                        return true;
                    }
                    Console.Write(" Kod serwisowy: ");
                    EnterMaintenance(Console.ReadLine() ?? "");
                    return true;

                case "X":
                    if (_machine.CurrentBalance > 0)
                    {
                        decimal refund = _machine.CurrentBalance;
                        _machine.CurrentBalance = 0;
                        _machine.UserWallet += refund;
                        _machine.ResetSession();
                        _machine.SetMessage($"AWARIA! Zwrócono Twoje {refund:0.00} zł do portfela. Wymagany serwis.", MessageType.Error);
                    }
                    else
                    {
                        _machine.ResetSession();
                        _machine.SetMessage("AWARIA: Zacięcie podajnika! Wymagana interwencja serwisu.", MessageType.Error);
                    }
                    _machine.ChangeState(new OutOfOrderState(_machine));
                    return true;

                case "0":
                    if (_machine.CurrentBalance > 0)
                    {
                        _machine.SetMessage("Masz pieniądze w automacie! Wciśnij [A], aby je odebrać przed wyjściem.", MessageType.Warning);
                        return true;
                    }
                    _machine.SaveState();
                    return false;

                default:
                    _machine.SetMessage("Nieznany wybór. Wpisz numer napoju (np. 1) lub literę z menu.", MessageType.Warning);
                    return true;
            }
        }

        public override void PayWithVipPoints()
        {
            if (_machine.ActiveVip == null)
            {
                _machine.SetMessage("Najpierw zaloguj się do Klubu VIP klawiszem [V].", MessageType.Warning);
                return;
            }

            if (_machine.Cart.Count == 0)
            {
                _machine.SetMessage("Koszyk jest pusty! Wybierz napoje przed odbiorem za punkty.", MessageType.Warning);
                return;
            }

            int neededPoints = _machine.GetCartPointsCost();
            if (_machine.ActiveVip.Points < neededPoints)
            {
                _machine.SetMessage($"Za mało punktów VIP! Potrzebujesz {neededPoints} pkt, a masz {_machine.ActiveVip.Points} pkt.", MessageType.Error);
                return;
            }

            _machine.ActivePaymentMethod = PaymentMethod.VipPoints;

            if (_machine.CartRequiresAgeVerification() && !_machine.IsAgeVerified)
            {
                _machine.SetMessage($"Produkt {_machine.LegalAgeLimit}+ w koszyku — wpisz swój {_machine.PeselLength}-cyfrowy numer PESEL.", MessageType.Warning);
                _machine.ChangeState(new AgeVerificationState(_machine));
                return;
            }

            _machine.ChangeState(new DispensingState(_machine));
            _machine.Dispense();
        }

        public override void OpenRoulette()
        {
            if (!_machine.IsAgeVerified)
            {
                _machine.PendingGame = PendingGameAfterKyc.Roulette;
                _machine.SetMessage($"Ruletka dostępna tylko dla pełnoletnich ({_machine.LegalAgeLimit}+) — wpisz swój {_machine.PeselLength}-cyfrowy numer PESEL.", MessageType.Warning);
                _machine.ChangeState(new AgeVerificationState(_machine));
                return;
            }

            if (_machine.CurrentBalance <= 0 && _machine.CasinoPaymentMethod == PaymentMethod.Cash)
            {
                _machine.CasinoPaymentMethod = PaymentMethod.Card;
            }

            _machine.SetMessage("Witaj przy stole ruletki! Wybierz zakład lub metodę płatności [M].", MessageType.Success);
            _machine.ChangeState(new RouletteState(_machine));
        }

        public override void OpenSlotMachine()
        {
            if (!_machine.IsAgeVerified)
            {
                _machine.PendingGame = PendingGameAfterKyc.SlotMachine;
                _machine.SetMessage($"Jednoręki bandyta dostępny tylko dla pełnoletnich ({_machine.LegalAgeLimit}+) — wpisz swój {_machine.PeselLength}-cyfrowy numer PESEL.", MessageType.Warning);
                _machine.ChangeState(new AgeVerificationState(_machine));
                return;
            }

            if (_machine.CurrentBalance <= 0 && _machine.CasinoPaymentMethod == PaymentMethod.Cash)
            {
                _machine.CasinoPaymentMethod = PaymentMethod.Card;
            }

            _machine.SetMessage("Witaj przy jednorękim bandycie! Wybierz stawkę lub użyj Free Spinów VIP [F].", MessageType.Success);
            _machine.ChangeState(new SlotMachineState(_machine));
        }

        public override void OpenBlackjack()
        {
            if (!_machine.IsAgeVerified)
            {
                _machine.PendingGame = PendingGameAfterKyc.Blackjack;
                _machine.SetMessage($"Blackjack dostępny tylko dla pełnoletnich ({_machine.LegalAgeLimit}+) — wpisz swój {_machine.PeselLength}-cyfrowy numer PESEL.", MessageType.Warning);
                _machine.ChangeState(new AgeVerificationState(_machine));
                return;
            }

            if (_machine.CurrentBalance <= 0 && _machine.CasinoPaymentMethod == PaymentMethod.Cash)
            {
                _machine.CasinoPaymentMethod = PaymentMethod.Card;
            }

            _machine.SetMessage("Witaj przy stole Blackjack 21! Postaw stawkę i zagraj przeciwko krupierowi.", MessageType.Success);
            _machine.ChangeState(new BlackjackState(_machine));
        }

        public override void SelectProductByCode(int code)
        {
            var prod = _machine.GetProduct(code);
            if (prod == null)
            {
                _machine.SetMessage($"Brak produktu o numerze [{code}].", MessageType.Error);
                return;
            }

            int inCart = _machine.Cart.ContainsKey(prod.Code) ? _machine.Cart[prod.Code] : 0;
            if (inCart + 1 > prod.Quantity)
            {
                _machine.SetMessage($"Brak większej liczby sztuk '{prod.Name}' w automacie.", MessageType.Warning);
                return;
            }

            _machine.Cart[prod.Code] = inCart + 1;
            decimal total = _machine.GetCartTotal();

            if (_machine.CurrentBalance >= total)
            {
                _machine.SetMessage($"Dodano [{prod.Code}] {prod.Name}. Masz wystarczająco gotówki — wciśnij [K], aby odebrać!", MessageType.Success);
            }
            else if (_machine.CurrentBalance > 0)
            {
                _machine.SetMessage($"Dodano [{prod.Code}] {prod.Name}. Brakuje jeszcze {total - _machine.CurrentBalance:0.00} zł — dorzuć [G].", MessageType.Info);
            }
            else
            {
                string kycHint = prod.IsAgeRestricted ? $" (wymagane KYC {_machine.LegalAgeLimit}+)" : "";
                string vipHint = _machine.ActiveVip != null ? $" lub [D] ({_machine.GetCartPointsCost()} pkt)" : "";
                _machine.SetMessage($"Dodano [{prod.Code}] {prod.Name}{kycHint}. Wybierz płatność: [G], [T], [B]{vipHint}.", MessageType.Success);
            }
        }

        public override void RemoveProductByCode(int code)
        {
            var prod = _machine.GetProduct(code);
            if (prod == null || !_machine.Cart.ContainsKey(prod.Code))
            {
                _machine.SetMessage($"Produkt o numerze [{code}] nie znajduje się w koszyku.", MessageType.Warning);
                return;
            }

            if (_machine.Cart[prod.Code] > 1)
                _machine.Cart[prod.Code]--;
            else
                _machine.Cart.Remove(prod.Code);

            if (_machine.Cart.Count == 0)
                _machine.IsDiscountApplied = false;

            _machine.SetMessage($"Usunięto 1 szt. '{prod.Name}' z koszyka.", MessageType.Info);
        }

        public override void ApplyPromoCode(string code)
        {
            if (_machine.Cart.Count == 0)
            {
                _machine.SetMessage("Najpierw wybierz przynajmniej jeden napój.", MessageType.Warning);
                return;
            }

            if (_machine.IsDiscountApplied)
            {
                _machine.SetMessage("Kod rabatowy jest już aktywny.", MessageType.Warning);
                return;
            }

            if (code.Trim().Equals(_machine.PromoCode, StringComparison.OrdinalIgnoreCase))
            {
                _machine.IsDiscountApplied = true;
                _machine.SetMessage($"Aktywowano rabat -{_machine.PromoDiscountPercent}%! Nowa kwota: {_machine.GetCartTotal():0.00} zł.", MessageType.Success);
            }
            else
            {
                _machine.SetMessage("Nieprawidłowy kod rabatowy.", MessageType.Error);
            }
        }

        public override void InsertMoney(decimal amount)
        {
            if (amount < 0.01m || Math.Round(amount, 2) != amount)
            {
                _machine.SetMessage("Podaj poprawną kwotę (minimum 0,01 zł).", MessageType.Error);
                return;
            }

            if (amount > _machine.UserWallet)
            {
                _machine.SetMessage($"Nie masz tyle gotówki w portfelu (masz: {_machine.UserWallet:0.00} zł).", MessageType.Error);
                return;
            }

            _machine.UserWallet -= amount;
            _machine.CurrentBalance += amount;
            _machine.CasinoPaymentMethod = PaymentMethod.Cash;

            if (_machine.Cart.Count > 0 && _machine.CurrentBalance >= _machine.GetCartTotal())
            {
                _machine.SetMessage($"Wrzucono {amount:0.00} zł. Wciśnij [K], aby odebrać napoje, lub zagraj ([L]/[J]/[H])!", MessageType.Success);
            }
            else
            {
                _machine.SetMessage($"Wrzucono {amount:0.00} zł. Wybierz napój [1-{_machine.Inventory.Count}], Ruletkę [L], Sloty [J] lub Blackjack [H].", MessageType.Success);
            }
        }

        public override void PayWithCash()
        {
            if (_machine.Cart.Count == 0)
            {
                _machine.SetMessage("Koszyk jest pusty! Wybierz najpierw numer napoju (np. 1).", MessageType.Warning);
                return;
            }

            decimal total = _machine.GetCartTotal();
            if (_machine.CurrentBalance < total)
            {
                _machine.SetMessage($"Za mało gotówki! Brakuje {total - _machine.CurrentBalance:0.00} zł. Wciśnij [G], aby dorzucić.", MessageType.Error);
                return;
            }

            _machine.ActivePaymentMethod = PaymentMethod.Cash;

            if (_machine.CartRequiresAgeVerification() && !_machine.IsAgeVerified)
            {
                _machine.SetMessage($"Produkt {_machine.LegalAgeLimit}+ w koszyku — wpisz swój {_machine.PeselLength}-cyfrowy numer PESEL.", MessageType.Warning);
                _machine.ChangeState(new AgeVerificationState(_machine));
                return;
            }

            _machine.ChangeState(new DispensingState(_machine));
            _machine.Dispense();
        }

        public override void PayWithCard()
        {
            if (_machine.Cart.Count == 0)
            {
                _machine.SetMessage("Koszyk jest pusty! Wybierz najpierw numer napoju (np. 1).", MessageType.Warning);
                return;
            }

            if (_machine.CurrentBalance > 0)
            {
                _machine.SetMessage("Masz już wrzuconą gotówkę — dokończ gotówką [K] lub ją odbierz [A].", MessageType.Warning);
                return;
            }

            decimal total = _machine.GetCartTotal();
            if (_machine.CardAccountBalance < total)
            {
                _machine.SetMessage($"Odmowa autoryzacji karty — brak środków (saldo: {_machine.CardAccountBalance:0.00} zł).", MessageType.Error);
                return;
            }

            _machine.ActivePaymentMethod = PaymentMethod.Card;

            if (_machine.CartRequiresAgeVerification() && !_machine.IsAgeVerified)
            {
                _machine.SetMessage($"Produkt {_machine.LegalAgeLimit}+ w koszyku — wpisz PESEL lub potwierdź wiek przez bank [2].", MessageType.Warning);
                _machine.ChangeState(new AgeVerificationState(_machine));
                return;
            }

            _machine.SetMessage($"Kwota do zatwierdzenia kartą (PIN): {total:0.00} zł.", MessageType.Info);
            _machine.ChangeState(new CardPaymentState(_machine));
        }

        public override void PayWithBlik()
        {
            if (_machine.Cart.Count == 0)
            {
                _machine.SetMessage("Koszyk jest pusty! Wybierz najpierw numer napoju (np. 1).", MessageType.Warning);
                return;
            }

            if (_machine.CurrentBalance > 0)
            {
                _machine.SetMessage("Masz już wrzuconą gotówkę — dokończ gotówką [K] lub ją odbierz [A].", MessageType.Warning);
                return;
            }

            _machine.ActivePaymentMethod = PaymentMethod.Blik;

            if (_machine.CartRequiresAgeVerification() && !_machine.IsAgeVerified)
            {
                _machine.SetMessage($"Produkt {_machine.LegalAgeLimit}+ w koszyku — wpisz PESEL lub potwierdź wiek przez bank [2].", MessageType.Warning);
                _machine.ChangeState(new AgeVerificationState(_machine));
                return;
            }

            _machine.SetMessage($"Kwota do zatwierdzenia kodem BLIK: {_machine.GetCartTotal():0.00} zł.", MessageType.Info);
            _machine.ChangeState(new BlikPaymentState(_machine));
        }

        public override void Cancel()
        {
            decimal refund = _machine.CurrentBalance;
            _machine.CurrentBalance = 0;
            _machine.UserWallet += refund;
            _machine.ResetSession();

            if (refund > 0)
                _machine.SetMessage($"Anulowano. Zwrócono {refund:0.00} zł do portfela.", MessageType.Info);
            else
                _machine.SetMessage("Wyczyszczono koszyk.", MessageType.Info);
        }

        public override void EnterMaintenance(string pin)
        {
            if (pin == _machine.ServicePin)
            {
                _machine.SetMessage("Zalogowano do panelu serwisowego.", MessageType.Success);
                _machine.ChangeState(new MaintenanceState(_machine));
            }
            else
            {
                _machine.SetMessage("Błędny kod serwisowy.", MessageType.Error);
            }
        }
    }

    public class VipPortalState : State
    {
        public VipPortalState(VendingMachine machine) : base(machine) { }
        public override string Name => "KLUB VIP — Program Lojalnościowy";
        public override bool ShowInventoryAndCart => false;

        public override void PrintMenu()
        {
            const int W = ConsoleBox.DefaultInnerWidth;

            ConsoleBox.Top(ConsoleColor.Yellow, W);
            ConsoleBox.Row(ConsoleColor.Yellow, " ZASADY KLUBU VIP (AKTUALNE STAWKI):", ConsoleColor.Yellow, W);
            ConsoleBox.Row(ConsoleColor.Yellow,
                $"   • Każda wydana 1,00 zł na napoje = +{_machine.PointsPerZlotyEarned} pkt VIP (x{_machine.HappyHourPointsMultiplier} w Happy Hour!)",
                ConsoleColor.White, W);
            ConsoleBox.Row(ConsoleColor.Yellow,
                $"   • {_machine.PointsPerZlotyRedeem} pkt VIP = 1,00 zł rabatu (darmowe napoje klawiszem [D])",
                ConsoleColor.White, W);
            ConsoleBox.Row(ConsoleColor.Yellow,
                $"   • {_machine.FreeSpinCostInPoints} pkt VIP = 1x FREE SPIN ({_machine.FreeSpinBaseStake:0.00} zł) w Jednorękim bandycie",
                ConsoleColor.White, W);
            ConsoleBox.Row(ConsoleColor.Yellow,
                $"   • Progi statusu: GOLD od {_machine.GoldVipThreshold:0} zł | PLATINUM od {_machine.PlatinumVipThreshold:0} zł",
                ConsoleColor.White, W);
            ConsoleBox.Row(ConsoleColor.Yellow,
                "   • Automatyczny e-paragon SMS bez wpisywania numeru",
                ConsoleColor.White, W);
            ConsoleBox.Bottom(ConsoleColor.Yellow, W);

            if (_machine.ActiveVip == null)
            {
                var testVip = _machine.VipDatabase[_machine.TestVipPhone];
                VendingMachine.WriteColored(" LOGOWANIE / REJESTRACJA:\n", ConsoleColor.Yellow);
                Console.WriteLine($"   [1] Zaloguj lub utwórz konto VIP (podaj {_machine.PhoneDigitsLength}-cyfrowy numer telefonu)");
                Console.WriteLine($"   [2] Szybkie logowanie testowe ({testVip.Name} — {testVip.PhoneNumber})");
                Console.WriteLine("   [3] Wróć do automatu");
            }
            else
            {
                var vip = _machine.ActiveVip;
                string tier = vip.GetTierName(_machine.GoldVipThreshold, _machine.PlatinumVipThreshold);
                VendingMachine.WriteColored($" ZALOGOWANO: {vip.Name} ({tier})  |  Wydano łącznie: {vip.TotalSpent:0.00} zł\n", ConsoleColor.Green);
                Console.WriteLine($"   [1] Wymień {_machine.FreeSpinCostInPoints} pkt VIP na 1 FREE SPIN ({_machine.FreeSpinBaseStake:0.00} zł) do slotów");
                Console.WriteLine("   [2] Wyloguj z konta VIP");
                Console.WriteLine("   [3] Wróć do automatu");
            }
        }

        public override bool HandleInput(string choice)
        {
            string input = choice.Trim();

            if (_machine.ActiveVip == null)
            {
                switch (input)
                {
                    case "1":
                        LoginOrRegister();
                        return true;
                    case "2":
                        _machine.ActiveVip = _machine.VipDatabase[_machine.TestVipPhone];
                        _machine.SetMessage($"Witaj ponownie, {_machine.ActiveVip.Name}! Masz {_machine.ActiveVip.Points} pkt VIP oraz {_machine.ActiveVip.FreeSpins} Free Spin(y).", MessageType.Success);
                        _machine.ChangeState(new ReadyState(_machine));
                        return true;
                    case "3":
                        _machine.SetMessage("Powrót do automatu.", MessageType.Info);
                        _machine.ChangeState(new ReadyState(_machine));
                        return true;
                    default:
                        _machine.SetMessage("Wybierz [1], [2] lub [3].", MessageType.Warning);
                        return true;
                }
            }
            else
            {
                switch (input)
                {
                    case "1":
                        if (_machine.ActiveVip.Points < _machine.FreeSpinCostInPoints)
                        {
                            _machine.SetMessage($"Brakuje {_machine.FreeSpinCostInPoints - _machine.ActiveVip.Points} pkt VIP do odebrania Free Spina.", MessageType.Error);
                            return true;
                        }
                        _machine.ActiveVip.Points -= _machine.FreeSpinCostInPoints;
                        _machine.ActiveVip.FreeSpins++;
                        _machine.SaveState();
                        _machine.SetMessage($"Wymieniono {_machine.FreeSpinCostInPoints} pkt na 1 FREE SPIN! Masz teraz {_machine.ActiveVip.FreeSpins} Free Spin(y).", MessageType.Success);
                        return true;

                    case "2":
                        string name = _machine.ActiveVip.Name;
                        _machine.ActiveVip = null;
                        _machine.SetMessage($"Wylogowano z konta VIP ({name}).", MessageType.Info);
                        _machine.ChangeState(new ReadyState(_machine));
                        return true;

                    case "3":
                        _machine.SetMessage("Powrót do automatu.", MessageType.Info);
                        _machine.ChangeState(new ReadyState(_machine));
                        return true;

                    default:
                        _machine.SetMessage("Wybierz [1], [2] lub [3].", MessageType.Warning);
                        return true;
                }
            }
        }

        private void LoginOrRegister()
        {
            Console.Write($" Podaj {_machine.PhoneDigitsLength}-cyfrowy numer telefonu: ");
            string digits = new string((Console.ReadLine() ?? "").Where(char.IsDigit).ToArray());

            if (digits.Length != _machine.PhoneDigitsLength)
            {
                _machine.SetMessage($"Numer telefonu musi mieć dokładnie {_machine.PhoneDigitsLength} cyfr.", MessageType.Error);
                return;
            }

            if (_machine.VipDatabase.TryGetValue(digits, out var existing))
            {
                _machine.ActiveVip = existing;
                _machine.SetMessage($"Witaj ponownie, {existing.Name}! Saldo: {existing.Points} pkt VIP, Free Spiny: {existing.FreeSpins}.", MessageType.Success);
                _machine.ChangeState(new ReadyState(_machine));
                return;
            }

            Console.Write(" Nowe konto VIP! Podaj swoje imię: ");
            string name = (Console.ReadLine() ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
                name = "Klient VIP";

            var created = new VipMember(digits, name, points: _machine.VipWelcomeBonusPoints, freeSpins: _machine.VipWelcomeBonusSpins);
            _machine.VipDatabase[digits] = created;
            _machine.ActiveVip = created;
            _machine.SaveState();

            _machine.SetMessage($"Utworzono konto VIP dla {created.Name}! Bonus powitalny: +{_machine.VipWelcomeBonusPoints} pkt i {_machine.VipWelcomeBonusSpins} FREE SPIN!", MessageType.Success);
            _machine.ChangeState(new ReadyState(_machine));
        }
    }

    public abstract class CasinoGameState : State
    {
        protected CasinoGameState(VendingMachine machine) : base(machine) { }
        public override bool ShowInventoryAndCart => false;
        public override ConsoleColor StateColor => ConsoleColor.Green;

        protected string GetActiveMethodDescription()
        {
            return _machine.CasinoPaymentMethod switch
            {
                PaymentMethod.Cash => $"GOTÓWKA W AUTOMACIE (saldo: {_machine.CurrentBalance:0.00} zł — wygrane do automatu)",
                PaymentMethod.Card => $"KARTA PŁATNICZA + PIN (saldo konta: {_machine.CardAccountBalance:0.00} zł — wygrane na konto)",
                PaymentMethod.Blik => $"BLIK (zewnętrzne konto bez limitu — wygrane na Twoje konto: {_machine.CardAccountBalance:0.00} zł)",
                _ => "GOTÓWKA"
            };
        }

        protected void SwitchPaymentMethod()
        {
            Console.WriteLine(" Wybierz metodę płatności w kasynie: [1] Gotówka  [2] Karta (PIN)  [3] BLIK (dowolne konto)");
            Console.Write(" Twój wybór: ");
            string pick = (Console.ReadLine() ?? "").Trim();

            switch (pick)
            {
                case "1":
                    _machine.CasinoPaymentMethod = PaymentMethod.Cash;
                    _machine.SetMessage("Ustawiono płatność GOTÓWKĄ wrzuconą do automatu.", MessageType.Success);
                    break;
                case "2":
                    _machine.CasinoPaymentMethod = PaymentMethod.Card;
                    _machine.SetMessage("Ustawiono płatność KARTĄ z potwierdzeniem PIN.", MessageType.Success);
                    break;
                case "3":
                    _machine.CasinoPaymentMethod = PaymentMethod.Blik;
                    _machine.SetMessage("Ustawiono płatność kodem BLIK (może być z dowolnego zewnętrznego konta).", MessageType.Success);
                    break;
                default:
                    _machine.SetMessage("Nie zmieniono metody płatności.", MessageType.Warning);
                    break;
            }
        }

        public override void InsertMoney(decimal amount)
        {
            if (amount < 0.01m || Math.Round(amount, 2) != amount)
            {
                _machine.SetMessage("Podaj poprawną kwotę (minimum 0,01 zł).", MessageType.Error);
                return;
            }

            if (amount > _machine.UserWallet)
            {
                _machine.SetMessage($"Nie masz tyle gotówki w portfelu (masz: {_machine.UserWallet:0.00} zł).", MessageType.Error);
                return;
            }

            _machine.UserWallet -= amount;
            _machine.CurrentBalance += amount;
            _machine.CasinoPaymentMethod = PaymentMethod.Cash;
            _machine.SetMessage($"Dorzucono {amount:0.00} zł. Przełączono płatność na GOTÓWKĘ (saldo: {_machine.CurrentBalance:0.00} zł).", MessageType.Success);
        }
    }

    public class BlackjackState : CasinoGameState
    {
        private readonly record struct Card(string Rank, string Suit)
        {
            public bool IsRed => Suit == "♥" || Suit == "♦";
            public string Label => $"{Rank}{Suit}";
            public int BaseValue => Rank switch
            {
                "A" => 11,
                "K" or "Q" or "J" => 10,
                _ => int.Parse(Rank)
            };
        }

        private static readonly string[] Ranks = { "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K", "A" };
        private static readonly string[] Suits = { "♠", "♥", "♦", "♣" };
        private static readonly Random Rng = new Random();

        private readonly List<Card> _playerHand = new List<Card>();
        private readonly List<Card> _dealerHand = new List<Card>();

        private bool _roundActive;
        private decimal _currentStake;
        private decimal _lastStake;
        private bool _isAllInRound;
        private string _activeMethodLabel = "GOTÓWKA";

        public BlackjackState(VendingMachine machine) : base(machine) { }
        public override string Name => $"BLACKJACK 21 {_machine.LegalAgeLimit}+ (Stół Kasynowy)";

        private static Card DrawCard()
            => new Card(Ranks[Rng.Next(Ranks.Length)], Suits[Rng.Next(Suits.Length)]);

        private static int CalculateScore(List<Card> hand)
        {
            int total = 0;
            int aces = 0;

            foreach (var c in hand)
            {
                total += c.BaseValue;
                if (c.Rank == "A") aces++;
            }

            while (total > 21 && aces > 0)
            {
                total -= 10;
                aces--;
            }

            return total;
        }

        private static void RenderHand(string ownerLabel, List<Card> hand, bool hideSecondCard)
        {
            Console.Write($"   {ownerLabel,-10}");
            for (int i = 0; i < hand.Count; i++)
            {
                if (hideSecondCard && i == 1)
                {
                    VendingMachine.WriteColored("[ ?? ] ", ConsoleColor.DarkGray);
                }
                else
                {
                    var card = hand[i];
                    ConsoleColor color = card.IsRed ? ConsoleColor.Red : ConsoleColor.White;
                    VendingMachine.WriteColored($"[{card.Label,3} ] ", color);
                }
            }

            int shownScore = hideSecondCard ? hand[0].BaseValue : CalculateScore(hand);
            string scoreText = hideSecondCard ? $"({shownScore} + ? pkt)" : $"({shownScore} pkt)";
            VendingMachine.WriteColored($" {scoreText}\n", shownScore == 21 && !hideSecondCard ? ConsoleColor.Green : ConsoleColor.Yellow);
        }

        public override void PrintMenu()
        {
            const int W = ConsoleBox.DefaultInnerWidth;

            ConsoleBox.Top(ConsoleColor.Green, W);
            ConsoleBox.Row(ConsoleColor.Green, "  BLACKJACK 21  •  Krupier dobiera do 16, pasuje na 17+", ConsoleColor.Green, W);
            ConsoleBox.Row(ConsoleColor.Green, "  Wygrana = x2  |  Naturalny Blackjack (A + 10/J/Q/K) = x2.5", ConsoleColor.DarkYellow, W);
            ConsoleBox.Bottom(ConsoleColor.Green, W);

            Console.Write(" Aktywna płatność: ");
            VendingMachine.WriteColored($"{GetActiveMethodDescription()}\n", ConsoleColor.Cyan);

            if (_playerHand.Count > 0)
            {
                Console.WriteLine();
                RenderHand("KRUPIER:", _dealerHand, hideSecondCard: _roundActive);
                RenderHand("GRACZ:", _playerHand, hideSecondCard: false);
                Console.WriteLine();
            }

            if (_roundActive)
            {
                VendingMachine.WriteColored($" AKTUALNA STAWKA: {_currentStake:0.00} zł  —  TWÓJ RUCH:\n", ConsoleColor.Yellow);
                Console.WriteLine("   [1] HIT   — Dobierz kolejną kartę");
                Console.WriteLine("   [2] STAND — Pas (ruch krupiera)");
                if (_playerHand.Count == 2)
                {
                    VendingMachine.WriteColored($"   [3] DOUBLE DOWN — Podwój stawkę (+{_currentStake:0.00} zł) i dobierz 1 kartę\n", ConsoleColor.Cyan);
                }
                return;
            }

            decimal available = _machine.GetAvailableCasinoFunds();
            string allInLabel = _machine.CasinoPaymentMethod == PaymentMethod.Blik
                ? "ALL-IN! Postaw dowolną kwotę kodem BLIK"
                : $"ALL-IN! Postaw wszystko ({available:0.00} zł)";

            VendingMachine.WriteColored(" NOWE ROZDANIE:\n", ConsoleColor.Yellow);
            Console.WriteLine("   [1] Zagraj za 5,00 zł");
            Console.WriteLine("   [2] Zagraj za 10,00 zł");
            Console.WriteLine("   [3] Zagraj za 25,00 zł");
            Console.WriteLine("   [4] Własna stawka");
            VendingMachine.WriteColored($"   [5] {allInLabel}\n", ConsoleColor.Red);

            if (_lastStake > 0)
            {
                VendingMachine.WriteColored($"   [P] Powtórz ostatnią stawkę ({_lastStake:0.00} zł)\n", ConsoleColor.Green);
            }

            VendingMachine.WriteColored(" PŁATNOŚĆ I NAWIGACJA:\n", ConsoleColor.DarkGray);
            Console.WriteLine("   [M] Zmień metodę płatności (Gotówka / Karta+PIN / BLIK)");
            Console.WriteLine($"   [G] Dorzuć gotówkę z portfela (portfel: {_machine.UserWallet:0.00} zł)");
            Console.WriteLine("   [W] Wróć do automatu");
        }

        public override bool HandleInput(string choice)
        {
            string input = choice.Trim().ToUpperInvariant();

            if (_roundActive)
            {
                switch (input)
                {
                    case "1":
                        PlayerHit();
                        return true;
                    case "2":
                        DealerPlayAndResolve();
                        return true;
                    case "3":
                        if (_playerHand.Count != 2)
                        {
                            _machine.SetMessage("Double Down dostępny tylko przy pierwszych 2 kartach.", MessageType.Warning);
                            return true;
                        }
                        PlayerDoubleDown();
                        return true;
                    default:
                        _machine.SetMessage("Trwa rozdanie! Wybierz [1] HIT, [2] STAND" + (_playerHand.Count == 2 ? " lub [3] DOUBLE DOWN." : "."), MessageType.Warning);
                        return true;
                }
            }

            switch (input)
            {
                case "1":
                    StartRound(5.00m);
                    return true;
                case "2":
                    StartRound(10.00m);
                    return true;
                case "3":
                    StartRound(25.00m);
                    return true;
                case "4":
                    string availHint = _machine.CasinoPaymentMethod == PaymentMethod.Blik
                        ? "dowolna kwota BLIK"
                        : $"dostępne: {_machine.GetAvailableCasinoFunds():0.00} zł";
                    Console.Write($" Podaj stawkę rozdania ({availHint}, min 1,00 zł): ");
                    if (decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out decimal customStake) && customStake >= 1.00m && Math.Round(customStake, 2) == customStake)
                        StartRound(customStake);
                    else
                        _machine.SetMessage("Nieprawidłowa stawka (minimum 1,00 zł).", MessageType.Error);
                    return true;
                case "5":
                    if (_machine.CasinoPaymentMethod == PaymentMethod.Blik)
                    {
                        Console.Write(" [BLIK ALL-IN] Podaj kwotę z kodu BLIK (min 1,00 zł): ");
                        if (decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out decimal blikAllIn) && blikAllIn >= 1.00m && Math.Round(blikAllIn, 2) == blikAllIn)
                            StartRound(blikAllIn, isAllIn: true);
                        else
                            _machine.SetMessage("Nieprawidłowa kwota ALL-IN BLIK (minimum 1,00 zł).", MessageType.Error);
                        return true;
                    }

                    decimal allInAmount = _machine.GetAvailableCasinoFunds();
                    if (allInAmount <= 0)
                    {
                        _machine.SetMessage("Brak środków do zagrania ALL-IN!", MessageType.Error);
                        return true;
                    }
                    StartRound(allInAmount, isAllIn: true);
                    return true;
                case "P":
                    if (_lastStake <= 0)
                    {
                        _machine.SetMessage("Brak poprzedniej stawki do powtórzenia.", MessageType.Warning);
                        return true;
                    }
                    StartRound(_lastStake);
                    return true;
                case "M":
                    SwitchPaymentMethod();
                    return true;
                case "G":
                    Console.Write($" Ile gotówki dorzucasz z portfela (masz {_machine.UserWallet:0.00} zł): ");
                    if (decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out decimal amount))
                        InsertMoney(amount);
                    else
                        _machine.SetMessage("Nieprawidłowa kwota.", MessageType.Error);
                    return true;
                case "W":
                    _machine.SetMessage($"Powrót do automatu. Gotówka w automacie: {_machine.CurrentBalance:0.00} zł | Konto: {_machine.CardAccountBalance:0.00} zł.", MessageType.Info);
                    _machine.ChangeState(new ReadyState(_machine));
                    return true;
                default:
                    _machine.SetMessage("Nieznana opcja. Wybierz [1–5], [P], [M], [G] lub [W].", MessageType.Warning);
                    return true;
            }
        }

        private void StartRound(decimal stake, bool isAllIn = false)
        {
            if (!_machine.AuthorizeCasinoStake(stake, out string methodLabel))
                return;

            _activeMethodLabel = methodLabel;
            _currentStake = stake;
            _lastStake = stake;
            _isAllInRound = isAllIn;

            _playerHand.Clear();
            _dealerHand.Clear();

            _playerHand.Add(DrawCard());
            _dealerHand.Add(DrawCard());
            _playerHand.Add(DrawCard());
            _dealerHand.Add(DrawCard());

            int playerScore = CalculateScore(_playerHand);
            int dealerScore = CalculateScore(_dealerHand);

            if (playerScore == 21)
            {
                _roundActive = false;
                if (dealerScore == 21)
                {
                    FinishRound(multiplier: 1m, payout: _currentStake, detail: "Oboje macie Naturalnego Blackjacka (21)!", isPush: true);
                }
                else
                {
                    decimal payout = Math.Round(_currentStake * 2.5m, 2);
                    FinishRound(multiplier: 2.5m, payout: payout, detail: "NATURALNY BLACKJACK 21!");
                }
                return;
            }

            _roundActive = true;
            _machine.SetMessage($"Rozdano karty! Masz {playerScore} pkt. Dobierz [1] HIT, pasuj [2] STAND lub podwój [3].", MessageType.Info);
        }

        private void PlayerHit()
        {
            _playerHand.Add(DrawCard());
            int score = CalculateScore(_playerHand);

            if (score > 21)
            {
                _roundActive = false;
                FinishRound(multiplier: 0m, payout: 0m, detail: $"FURA ({score} pkt > 21)!");
            }
            else if (score == 21)
            {
                DealerPlayAndResolve();
            }
            else
            {
                _machine.SetMessage($"Dobrano kartę — masz teraz {score} pkt. [1] HIT lub [2] STAND.", MessageType.Info);
            }
        }

        private void PlayerDoubleDown()
        {
            if (!_machine.AuthorizeCasinoStake(_currentStake, out _))
                return;

            _currentStake *= 2m;
            _playerHand.Add(DrawCard());
            int score = CalculateScore(_playerHand);

            if (score > 21)
            {
                _roundActive = false;
                FinishRound(multiplier: 0m, payout: 0m, detail: $"DOUBLE DOWN — FURA ({score} pkt > 21)!");
                return;
            }

            DealerPlayAndResolve();
        }

        private void DealerPlayAndResolve()
        {
            _roundActive = false;

            while (CalculateScore(_dealerHand) < 17)
            {
                _dealerHand.Add(DrawCard());
            }

            int playerScore = CalculateScore(_playerHand);
            int dealerScore = CalculateScore(_dealerHand);

            if (dealerScore > 21)
            {
                FinishRound(multiplier: 2m, payout: _currentStake * 2m, detail: $"Krupier ma furę ({dealerScore} pkt)! Twój wynik: {playerScore} pkt.");
            }
            else if (playerScore > dealerScore)
            {
                FinishRound(multiplier: 2m, payout: _currentStake * 2m, detail: $"Wygrywasz {playerScore} pkt do {dealerScore} pkt krupiera!");
            }
            else if (playerScore == dealerScore)
            {
                FinishRound(multiplier: 1m, payout: _currentStake, detail: $"Remis punktowy ({playerScore} : {dealerScore}).", isPush: true);
            }
            else
            {
                FinishRound(multiplier: 0m, payout: 0m, detail: $"Krupier wygrywa {dealerScore} pkt do Twoich {playerScore} pkt.");
            }
        }

        private void FinishRound(decimal multiplier, decimal payout, string detail, bool isPush = false)
        {
            if (payout > 0m)
            {
                _machine.CreditCasinoWinnings(payout);
            }

            VendingMachine.ClearScreenFull();
            Console.WriteLine();
            VendingMachine.WriteColored("   KOŃCOWY UKŁAD KART NA STOLE:\n\n", ConsoleColor.Yellow);
            RenderHand("KRUPIER:", _dealerHand, hideSecondCard: false);
            RenderHand("GRACZ:", _playerHand, hideSecondCard: false);

            VendingMachine.ShowCasinoResultBanner(
                _currentStake,
                multiplier,
                payout,
                detail,
                _isAllInRound,
                _machine.GetAvailableCasinoFunds(),
                isPush: isPush);

            string allInTag = _isAllInRound ? " [ALL-IN]" : "";
            string target = _machine.CasinoPaymentMethod == PaymentMethod.Cash ? "do automatu" : "na konto";

            if (isPush)
            {
                _machine.SetMessage($"[{_activeMethodLabel}{allInTag}] REMIS (PUSH) — {detail} Zwrot {_currentStake:0.00} zł ({target}).", MessageType.Warning);
            }
            else if (multiplier > 0m)
            {
                string prefix = multiplier >= 2.5m ? "BLACKJACK x2.5!!" : "WYGRANA!";
                _machine.SetMessage($"[{_activeMethodLabel}{allInTag}] {prefix} {detail} +{payout:0.00} zł ({target})!", MessageType.Success);
            }
            else
            {
                _machine.SetMessage($"[{_activeMethodLabel}{allInTag}] PRZEGRANA — {detail} Strata -{_currentStake:0.00} zł.", MessageType.Error);
            }
        }
    }

    public class SlotMachineState : CasinoGameState
    {
        private static readonly string[] ReelsPool =
        {
            "7",
            "$", "$",
            "#", "#",
            "@", "@", "@",
            "%", "%", "%",
            "&", "&", "&", "&",
            "*", "*", "*", "*", "*"
        };

        private static readonly HashSet<string> PairPayingSymbols = new HashSet<string>
        {
            "7", "$", "#", "@", "%"
        };

        private static readonly string[] VisualSymbols = { "7", "$", "#", "@", "%", "&", "*" };
        private static readonly Random Rng = new Random();

        private string[]? _lastReels;
        private decimal _lastStake;
        private bool _isSpinning;

        public SlotMachineState(VendingMachine machine) : base(machine) { }
        public override string Name => $"JEDNORĘKI BANDYTA {_machine.LegalAgeLimit}+ (3 Bębny)";

        private static ConsoleColor GetSymbolColor(string sym)
        {
            return sym switch
            {
                "7" => ConsoleColor.Red,
                "$" => ConsoleColor.Yellow,
                "#" => ConsoleColor.Cyan,
                "@" => ConsoleColor.Green,
                "%" => ConsoleColor.Magenta,
                "&" => ConsoleColor.DarkYellow,
                _ => ConsoleColor.DarkGray
            };
        }

        private static void DrawReelsBox(string s1, string s2, string s3, bool lock1 = true, bool lock2 = true, bool lock3 = true)
        {
            Console.Write("   BEBNY:  ");
            VendingMachine.WriteColored("+-----+ +-----+ +-----+   \n", ConsoleColor.Cyan);
            Console.Write("           ");

            string[] syms = { s1, s2, s3 };
            for (int i = 0; i < 3; i++)
            {
                VendingMachine.WriteColored("|  ", ConsoleColor.Cyan);
                VendingMachine.WriteColored(syms[i], GetSymbolColor(syms[i]));
                VendingMachine.WriteColored("  | ", ConsoleColor.Cyan);
            }

            Console.Write("  \n           ");
            VendingMachine.WriteColored("+-----+ +-----+ +-----+   \n", ConsoleColor.Cyan);
            Console.Write("            ");
            VendingMachine.WriteColored(lock1 ? "[OK]    " : "[>>]    ", lock1 ? ConsoleColor.Green : ConsoleColor.DarkGray);
            VendingMachine.WriteColored(lock2 ? "[OK]    " : "[>>]    ", lock2 ? ConsoleColor.Green : ConsoleColor.DarkGray);
            VendingMachine.WriteColored(lock3 ? "[OK]      \n" : "[>>]      \n", lock3 ? ConsoleColor.Green : ConsoleColor.DarkGray);
        }

        private static void AnimateSlotSpin(string final1, string final2, string final3)
        {
            Console.WriteLine();
            VendingMachine.WriteColored("   LOSOWANIE UKLADU BEBNOW...\n\n", ConsoleColor.Yellow);

            bool cursorVisible = true;
            if (OperatingSystem.IsWindows())
            {
                cursorVisible = Console.CursorVisible;
                Console.CursorVisible = false;
            }

            try
            {
                int startTop = VendingMachine.ReserveConsoleBlock(4);
                int totalFrames = 21;

                for (int frame = 1; frame <= totalFrames; frame++)
                {
                    bool lock1 = frame >= 10;
                    bool lock2 = frame >= 16;
                    bool lock3 = frame == totalFrames;

                    string s1 = lock1 ? final1 : VisualSymbols[(frame + 0) % VisualSymbols.Length];
                    string s2 = lock2 ? final2 : VisualSymbols[(frame + 3) % VisualSymbols.Length];
                    string s3 = lock3 ? final3 : VisualSymbols[(frame + 5) % VisualSymbols.Length];

                    Console.SetCursorPosition(0, startTop);
                    DrawReelsBox(s1, s2, s3, lock1, lock2, lock3);

                    int delay = frame < 10 ? 45 : (frame < 16 ? 80 : 125);
                    Thread.Sleep(delay);
                }

                Thread.Sleep(250);
            }
            finally
            {
                if (OperatingSystem.IsWindows())
                    Console.CursorVisible = cursorVisible;
            }
        }

        public override void PrintMenu()
        {
            const int W = ConsoleBox.DefaultInnerWidth;
            decimal available = _machine.GetAvailableCasinoFunds();
            string allInLabel = _machine.CasinoPaymentMethod == PaymentMethod.Blik
                ? "ALL-IN! Postaw dowolną kwotę kodem BLIK"
                : $"ALL-IN! Postaw wszystko ({available:0.00} zł)";

            ConsoleBox.Top(ConsoleColor.Yellow, W);
            ConsoleBox.Row(ConsoleColor.Yellow, "  JEDNORĘKI BANDYTA 777  •  Tabela wypłat:", ConsoleColor.Yellow, W);
            ConsoleBox.Row(ConsoleColor.Yellow, "  777 = x50 | $$$ = x20 | ### = x12 | @@@ = x8 | %%% = x6", ConsoleColor.DarkYellow, W);
            ConsoleBox.Row(ConsoleColor.Yellow, "  &&& = x4  | *** = x3  | Para figur (7/$/#/@/%) = x1.5", ConsoleColor.DarkYellow, W);
            ConsoleBox.Bottom(ConsoleColor.Yellow, W);

            Console.Write(" Aktywna płatność: ");
            VendingMachine.WriteColored($"{GetActiveMethodDescription()}\n", ConsoleColor.Cyan);

            if (_lastReels != null)
            {
                Console.WriteLine();
                DrawReelsBox(_lastReels[0], _lastReels[1], _lastReels[2]);
                Console.WriteLine();
            }

            VendingMachine.WriteColored(" ZAKRĘĆ:\n", ConsoleColor.Yellow);
            Console.WriteLine("   [1] Zakręć za 1,00 zł");
            Console.WriteLine("   [2] Zakręć za 5,00 zł");
            Console.WriteLine("   [3] Zakręć za 20,00 zł");
            Console.WriteLine("   [4] Zakręć za własną stawkę");
            VendingMachine.WriteColored($"   [5] {allInLabel}\n", ConsoleColor.Red);

            if (_machine.ActiveVip != null)
            {
                if (_machine.ActiveVip.FreeSpins > 0)
                    VendingMachine.WriteColored($"   [F] UŻYJ DARMOWEGO SPINU VIP (masz: {_machine.ActiveVip.FreeSpins} szt., wartość {_machine.FreeSpinBaseStake:0.00} zł)\n", ConsoleColor.Yellow);
                else if (_machine.ActiveVip.Points >= _machine.FreeSpinCostInPoints)
                    VendingMachine.WriteColored($"   [F] Wymień {_machine.FreeSpinCostInPoints} pkt VIP i zakręć FREE SPINEM!\n", ConsoleColor.Yellow);
            }

            if (_lastStake > 0)
            {
                VendingMachine.WriteColored($"   [P] Powtórz ostatni obrót ({_lastStake:0.00} zł)\n", ConsoleColor.Green);
            }

            VendingMachine.WriteColored(" PŁATNOŚĆ I NAWIGACJA:\n", ConsoleColor.DarkGray);
            Console.WriteLine("   [M] Zmień metodę płatności (Gotówka / Karta+PIN / BLIK)");
            Console.WriteLine($"   [G] Dorzuć gotówkę z portfela (portfel: {_machine.UserWallet:0.00} zł)");
            Console.WriteLine("   [W] Wróć do automatu (kup napoje lub wypłać gotówkę [A])");
        }

        public override bool HandleInput(string choice)
        {
            if (_isSpinning)
                return true;

            string input = choice.Trim().ToUpperInvariant();

            switch (input)
            {
                case "1":
                    Spin(1.00m);
                    return true;
                case "2":
                    Spin(5.00m);
                    return true;
                case "3":
                    Spin(20.00m);
                    return true;
                case "4":
                    string availHint = _machine.CasinoPaymentMethod == PaymentMethod.Blik
                        ? "dowolna kwota BLIK"
                        : $"dostępne: {_machine.GetAvailableCasinoFunds():0.00} zł";
                    Console.Write($" Podaj stawkę obrotu ({availHint}, min 0,50 zł): ");
                    if (decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out decimal customStake) && customStake >= 0.50m && Math.Round(customStake, 2) == customStake)
                        Spin(customStake);
                    else
                        _machine.SetMessage("Nieprawidłowa stawka (minimum 0,50 zł).", MessageType.Error);
                    return true;
                case "5":
                    if (_machine.CasinoPaymentMethod == PaymentMethod.Blik)
                    {
                        Console.Write(" [BLIK ALL-IN] Podaj kwotę z kodu BLIK (min 0,50 zł): ");
                        if (decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out decimal blikAllIn) && blikAllIn >= 0.50m && Math.Round(blikAllIn, 2) == blikAllIn)
                            Spin(blikAllIn, isAllIn: true);
                        else
                            _machine.SetMessage("Nieprawidłowa kwota ALL-IN BLIK (minimum 0,50 zł).", MessageType.Error);
                        return true;
                    }

                    decimal allInAmount = _machine.GetAvailableCasinoFunds();
                    if (allInAmount <= 0)
                    {
                        _machine.SetMessage("Brak środków do zagrania ALL-IN!", MessageType.Error);
                        return true;
                    }
                    Spin(allInAmount, isAllIn: true);
                    return true;
                case "F":
                    HandleVipFreeSpin();
                    return true;
                case "P":
                    if (_lastStake <= 0)
                    {
                        _machine.SetMessage("Brak poprzedniego obrotu do powtórzenia.", MessageType.Warning);
                        return true;
                    }
                    Spin(_lastStake);
                    return true;
                case "M":
                    SwitchPaymentMethod();
                    return true;
                case "G":
                    Console.Write($" Ile gotówki dorzucasz z portfela (masz {_machine.UserWallet:0.00} zł): ");
                    if (decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out decimal amount))
                        InsertMoney(amount);
                    else
                        _machine.SetMessage("Nieprawidłowa kwota.", MessageType.Error);
                    return true;
                case "W":
                    _machine.SetMessage($"Powrót do automatu. Gotówka w automacie: {_machine.CurrentBalance:0.00} zł | Konto: {_machine.CardAccountBalance:0.00} zł.", MessageType.Info);
                    _machine.ChangeState(new ReadyState(_machine));
                    return true;
                default:
                    _machine.SetMessage("Nieznana opcja. Wybierz [1–5], [F], [P], [M], [G] lub [W].", MessageType.Warning);
                    return true;
            }
        }

        private void HandleVipFreeSpin()
        {
            if (_machine.ActiveVip == null)
            {
                _machine.SetMessage("Free Spiny są dostępne tylko dla zalogowanych członków Klubu VIP [V].", MessageType.Warning);
                return;
            }

            if (_machine.ActiveVip.FreeSpins <= 0)
            {
                if (_machine.ActiveVip.Points >= _machine.FreeSpinCostInPoints)
                {
                    _machine.ActiveVip.Points -= _machine.FreeSpinCostInPoints;
                    _machine.ActiveVip.FreeSpins++;
                }
                else
                {
                    _machine.SetMessage($"Brak dostępnych Free Spinów oraz za mało punktów VIP (wymagane {_machine.FreeSpinCostInPoints} pkt).", MessageType.Error);
                    return;
                }
            }

            _machine.ActiveVip.FreeSpins--;
            _machine.SaveState();
            Spin(_machine.FreeSpinBaseStake, isAllIn: false, isFreeSpin: true);
        }

        private void Spin(decimal stake, bool isAllIn = false, bool isFreeSpin = false)
        {
            if (_isSpinning)
                return;

            _isSpinning = true;
            try
            {
                string methodLabel;
                if (isFreeSpin)
                {
                    methodLabel = "VIP FREE SPIN";
                }
                else
                {
                    if (!_machine.AuthorizeCasinoStake(stake, out methodLabel))
                        return;
                    _lastStake = stake;
                }

                string allInTag = isAllIn ? " [ALL-IN]" : "";

                string r1 = ReelsPool[Rng.Next(ReelsPool.Length)];
                string r2 = ReelsPool[Rng.Next(ReelsPool.Length)];
                string r3 = ReelsPool[Rng.Next(ReelsPool.Length)];
                _lastReels = new[] { r1, r2, r3 };

                AnimateSlotSpin(r1, r2, r3);

                decimal multiplier = 0m;
                string winTitle = "";

                if (r1 == r2 && r2 == r3)
                {
                    switch (r1)
                    {
                        case "7":
                            multiplier = 50m;
                            winTitle = "JACKPOT 777";
                            break;
                        case "$":
                            multiplier = 20m;
                            winTitle = "TRZY DOLARY $$$";
                            break;
                        case "#":
                            multiplier = 12m;
                            winTitle = "TRZY SZTABKI ###";
                            break;
                        case "@":
                            multiplier = 8m;
                            winTitle = "TRZY ZNAKI @@@";
                            break;
                        case "%":
                            multiplier = 6m;
                            winTitle = "TRZY PROCENTY %%%";
                            break;
                        case "&":
                            multiplier = 4m;
                            winTitle = "TRZY ZNAKI &&&";
                            break;
                        case "*":
                            multiplier = 3m;
                            winTitle = "TRZY GWIAZDKI ***";
                            break;
                    }
                }
                else
                {
                    string? matchedPair = null;
                    if (r1 == r2 && PairPayingSymbols.Contains(r1)) matchedPair = r1;
                    else if (r2 == r3 && PairPayingSymbols.Contains(r2)) matchedPair = r2;
                    else if (r1 == r3 && PairPayingSymbols.Contains(r1)) matchedPair = r1;

                    if (matchedPair != null)
                    {
                        multiplier = 1.5m;
                        winTitle = $"PARA [{matchedPair}{matchedPair}]";
                    }
                }

                decimal payout = multiplier > 0m ? Math.Round(stake * multiplier, 2) : 0m;
                if (payout > 0m)
                {
                    _machine.CreditCasinoWinnings(payout);
                }

                string detailText = multiplier > 0m ? winTitle : $"Układ [{r1} {r2} {r3}]";
                VendingMachine.ShowCasinoResultBanner(
                    isFreeSpin ? 0m : stake,
                    multiplier,
                    payout,
                    detailText,
                    isAllIn,
                    _machine.GetAvailableCasinoFunds());

                if (multiplier > 0m)
                {
                    string tierPrefix = multiplier >= 25m ? "JACKPOT!"
                                      : multiplier >= 14m ? "MEGA WIN!!"
                                      : multiplier >= 5m ? "BIG WIN!"
                                      : "WIN!";
                    string target = _machine.CasinoPaymentMethod == PaymentMethod.Cash ? "do automatu" : "na konto";
                    _machine.SetMessage($"[{methodLabel}{allInTag}] {tierPrefix} {winTitle} (x{multiplier})! Wygrywasz +{payout:0.00} zł ({target})!", MessageType.Success);
                }
                else if (isFreeSpin)
                {
                    _machine.SetMessage($"[VIP FREE SPIN] Brak wygranej — układ [{r1} {r2} {r3}]. Nic nie straciłeś!", MessageType.Info);
                }
                else
                {
                    string bustInfo = (!isAllIn && _machine.GetAvailableCasinoFunds() <= 0m) ? " (SALDO WYCZYSZCZONE!)" : "";
                    _machine.SetMessage($"[{methodLabel}{allInTag}] PRZEGRANA{bustInfo} — układ [{r1} {r2} {r3}]. Strata -{stake:0.00} zł.", MessageType.Error);
                }
            }
            finally
            {
                _isSpinning = false;
            }
        }
    }

    public class RouletteState : CasinoGameState
    {
        private static readonly HashSet<int> RedNumbers = new HashSet<int>
        {
            1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36
        };

        private static readonly int[] WheelOrder =
        {
            0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10,
            5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26
        };

        private static readonly Random Rng = new Random();

        private int? _lastSpinNumber;
        private string _lastBetDescription = "";
        private int _lastBetType;
        private int _lastBetExactNumber;
        private decimal _lastBetStake;

        public RouletteState(VendingMachine machine) : base(machine) { }
        public override string Name => $"RULETKA {_machine.LegalAgeLimit}+ (Europejska 0–36)";

        private static void AnimateRouletteSpin(int finalNumber)
        {
            Console.WriteLine();
            VendingMachine.WriteColored("   KRĘCENIE KOŁEM RULETKI...\n\n", ConsoleColor.Magenta);

            bool cursorVisible = true;
            if (OperatingSystem.IsWindows())
            {
                cursorVisible = Console.CursorVisible;
                Console.CursorVisible = false;
            }

            try
            {
                int startTop = VendingMachine.ReserveConsoleBlock(2);
                int finalIdx = Array.IndexOf(WheelOrder, finalNumber);
                if (finalIdx < 0) finalIdx = 0;

                int steps = 28;
                int startIdx = (finalIdx - (steps - 1) + WheelOrder.Length * 5) % WheelOrder.Length;

                for (int i = 0; i < steps; i++)
                {
                    int currentIdx = (startIdx + i) % WheelOrder.Length;
                    int prevIdx = (currentIdx - 1 + WheelOrder.Length) % WheelOrder.Length;
                    int nextIdx = (currentIdx + 1) % WheelOrder.Length;

                    int num = WheelOrder[currentIdx];
                    int prevNum = WheelOrder[prevIdx];
                    int nextNum = WheelOrder[nextIdx];

                    string colorName = GetColorName(num);
                    ConsoleColor numColor = num == 0 ? ConsoleColor.Green
                                          : (RedNumbers.Contains(num) ? ConsoleColor.Red : ConsoleColor.White);

                    Console.SetCursorPosition(0, startTop);
                    Console.Write("   KOLO:  ");
                    VendingMachine.WriteColored($" {prevNum,2} ", ConsoleColor.DarkGray);
                    VendingMachine.WriteColored("-> ", ConsoleColor.Yellow);
                    VendingMachine.WriteColored($"[ {num,2} - {colorName,-8} ]", numColor);
                    VendingMachine.WriteColored(" <-", ConsoleColor.Yellow);
                    VendingMachine.WriteColored($" {nextNum,2}     \n", ConsoleColor.DarkGray);

                    int delay = i < 14 ? 40 : (i < 21 ? 95 : (i < 25 ? 185 : 310));
                    Thread.Sleep(delay);
                }

                Thread.Sleep(250);
            }
            finally
            {
                if (OperatingSystem.IsWindows())
                    Console.CursorVisible = cursorVisible;
            }
        }

        public override void PrintMenu()
        {
            const int W = ConsoleBox.DefaultInnerWidth;
            decimal available = _machine.GetAvailableCasinoFunds();
            string allInLabel = _machine.CasinoPaymentMethod == PaymentMethod.Blik
                ? "ALL-IN! Postaw dowolną kwotę kodem BLIK na wybrany zakład"
                : $"ALL-IN! Postaw wszystko ({available:0.00} zł) na wybrany zakład";

            ConsoleBox.Top(ConsoleColor.Magenta, W);
            ConsoleBox.Row(ConsoleColor.Magenta, "  STÓŁ RULETKI  •  Kasetka bez limitu na wypłaty", ConsoleColor.Magenta, W);
            ConsoleBox.Bottom(ConsoleColor.Magenta, W);

            Console.Write(" Aktywna płatność: ");
            VendingMachine.WriteColored($"{GetActiveMethodDescription()}\n", ConsoleColor.Cyan);

            if (_lastSpinNumber.HasValue)
            {
                int num = _lastSpinNumber.Value;
                string colorName = GetColorName(num);
                ConsoleColor numColor = num == 0 ? ConsoleColor.Green : (RedNumbers.Contains(num) ? ConsoleColor.Red : ConsoleColor.White);

                Console.Write(" Ostatnie losowanie: ");
                VendingMachine.WriteColored($"[ {num} — {colorName} ]\n\n", numColor);
            }

            VendingMachine.WriteColored(" ZAKŁADY:\n", ConsoleColor.Yellow);
            Console.WriteLine("   [1] Postaw na CZERWONE       (wygrana x2)");
            Console.WriteLine("   [2] Postaw na CZARNE         (wygrana x2)");
            Console.WriteLine("   [3] Postaw na ZIELONE [0]    (wygrana x14)");
            Console.WriteLine("   [4] Postaw na LICZBĘ 0–36    (wygrana x36)");
            VendingMachine.WriteColored($"   [5] {allInLabel}\n", ConsoleColor.Red);

            if (_lastBetStake > 0)
            {
                VendingMachine.WriteColored($"   [P] Powtórz ostatni zakład ({_lastBetDescription} za {_lastBetStake:0.00} zł)\n", ConsoleColor.Green);
            }

            VendingMachine.WriteColored(" PŁATNOŚĆ I NAWIGACJA:\n", ConsoleColor.DarkGray);
            Console.WriteLine("   [M] Zmień metodę płatności (Gotówka / Karta+PIN / BLIK)");
            Console.WriteLine($"   [G] Dorzuć gotówkę z portfela (portfel: {_machine.UserWallet:0.00} zł)");
            Console.WriteLine("   [W] Wróć do automatu (kup napoje lub wypłać gotówkę [A])");
        }

        public override bool HandleInput(string choice)
        {
            string input = choice.Trim().ToUpperInvariant();

            switch (input)
            {
                case "1":
                case "2":
                case "3":
                    int betType = int.Parse(input);
                    if (!AskForStake(out decimal stake))
                        return true;
                    Spin(betType, 0, stake);
                    return true;

                case "4":
                    Console.Write(" Wybierz liczbę od 0 do 36: ");
                    if (!int.TryParse(Console.ReadLine(), out int exactNum) || exactNum < 0 || exactNum > 36)
                    {
                        _machine.SetMessage("Podaj poprawną liczbę całkowitą z zakresu 0–36.", MessageType.Error);
                        return true;
                    }
                    if (!AskForStake(out decimal exactStake))
                        return true;
                    Spin(4, exactNum, exactStake);
                    return true;

                case "5":
                    HandleAllInRoulette();
                    return true;

                case "P":
                    if (_lastBetStake <= 0)
                    {
                        _machine.SetMessage("Brak poprzedniego zakładu do powtórzenia.", MessageType.Warning);
                        return true;
                    }
                    Spin(_lastBetType, _lastBetExactNumber, _lastBetStake);
                    return true;

                case "M":
                    SwitchPaymentMethod();
                    return true;

                case "G":
                    Console.Write($" Ile gotówki dorzucasz z portfela (masz {_machine.UserWallet:0.00} zł): ");
                    if (decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out decimal amount))
                        InsertMoney(amount);
                    else
                        _machine.SetMessage("Nieprawidłowa kwota.", MessageType.Error);
                    return true;

                case "W":
                    _machine.SetMessage($"Powrót do automatu. Gotówka w automacie: {_machine.CurrentBalance:0.00} zł | Konto: {_machine.CardAccountBalance:0.00} zł.", MessageType.Info);
                    _machine.ChangeState(new ReadyState(_machine));
                    return true;

                default:
                    _machine.SetMessage("Nieznana opcja. Wybierz [1–5], [P], [M], [G] lub [W].", MessageType.Warning);
                    return true;
            }
        }

        private void HandleAllInRoulette()
        {
            decimal allInStake;

            if (_machine.CasinoPaymentMethod == PaymentMethod.Blik)
            {
                Console.Write(" [BLIK ALL-IN] Podaj kwotę z kodu BLIK (min 0,50 zł): ");
                if (!decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out allInStake) || allInStake < 0.50m || Math.Round(allInStake, 2) != allInStake)
                {
                    _machine.SetMessage("Nieprawidłowa kwota ALL-IN BLIK (minimum 0,50 zł).", MessageType.Error);
                    return;
                }
            }
            else
            {
                allInStake = _machine.GetAvailableCasinoFunds();
                if (allInStake <= 0)
                {
                    _machine.SetMessage("Brak środków do zagrania ALL-IN!", MessageType.Error);
                    return;
                }
            }

            Console.WriteLine($" [ALL-IN: {allInStake:0.00} zł] Na co stawiasz wszystko? [1] Czerwone  [2] Czarne  [3] Zielone (0)  [4] Liczba 0–36");
            Console.Write(" Twój wybór: ");
            string pick = (Console.ReadLine() ?? "").Trim();

            if (pick == "1" || pick == "2" || pick == "3")
            {
                Spin(int.Parse(pick), 0, allInStake, isAllIn: true);
            }
            else if (pick == "4")
            {
                Console.Write(" Wybierz liczbę od 0 do 36: ");
                if (!int.TryParse(Console.ReadLine(), out int exactNum) || exactNum < 0 || exactNum > 36)
                {
                    _machine.SetMessage("Podaj poprawną liczbę całkowitą z zakresu 0–36.", MessageType.Error);
                    return;
                }
                Spin(4, exactNum, allInStake, isAllIn: true);
            }
            else
            {
                _machine.SetMessage("Anulowano zakład ALL-IN.", MessageType.Warning);
            }
        }

        private bool AskForStake(out decimal stake)
        {
            stake = 0;

            if (_machine.CasinoPaymentMethod == PaymentMethod.Blik)
            {
                Console.Write(" Podaj stawkę zakładu BLIK (dowolna kwota z kodu BLIK, min 0,50 zł): ");
                if (!decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out stake) || stake < 0.50m || Math.Round(stake, 2) != stake)
                {
                    _machine.SetMessage("Minimalna stawka zakładu to 0,50 zł.", MessageType.Error);
                    return false;
                }
                return true;
            }

            decimal available = _machine.GetAvailableCasinoFunds();

            if (available <= 0)
            {
                string hint = _machine.CasinoPaymentMethod == PaymentMethod.Cash
                    ? "Wrzuć gotówkę [G] lub zmień metodę na Kartę/BLIK klawiszem [M]."
                    : "Brak środków na koncie bankowym.";
                _machine.SetMessage($"Brak środków do gry! {hint}", MessageType.Error);
                return false;
            }

            Console.Write($" Podaj stawkę zakładu (dostępne: {available:0.00} zł, min 0,50 zł): ");
            if (!decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out stake) || stake < 0.50m || Math.Round(stake, 2) != stake)
            {
                _machine.SetMessage("Minimalna stawka zakładu to 0,50 zł.", MessageType.Error);
                return false;
            }

            return true;
        }

        private void Spin(int betType, int exactNumber, decimal stake, bool isAllIn = false)
        {
            if (!_machine.AuthorizeCasinoStake(stake, out string methodLabel))
                return;

            string allInTag = isAllIn ? " [ALL-IN]" : "";

            int multiplier = betType switch
            {
                1 => 2,
                2 => 2,
                3 => 14,
                4 => 36,
                _ => 2
            };

            string betDesc = betType switch
            {
                1 => "CZERWONE",
                2 => "CZARNE",
                3 => "ZIELONE (0)",
                4 => $"LICZBA {exactNumber}",
                _ => ""
            };

            _lastBetType = betType;
            _lastBetExactNumber = exactNumber;
            _lastBetStake = stake;
            _lastBetDescription = betDesc;

            int drawn = Rng.Next(0, 37);
            _lastSpinNumber = drawn;

            AnimateRouletteSpin(drawn);

            bool won = betType switch
            {
                1 => drawn != 0 && RedNumbers.Contains(drawn),
                2 => drawn != 0 && !RedNumbers.Contains(drawn),
                3 => drawn == 0,
                4 => drawn == exactNumber,
                _ => false
            };

            decimal effectiveMult = won ? multiplier : 0m;
            decimal payout = won ? stake * multiplier : 0m;
            if (payout > 0m)
            {
                _machine.CreditCasinoWinnings(payout);
            }

            string drawnLabel = $"{drawn} ({GetColorName(drawn)})";
            string detailText = won
                ? $"Wypadło {drawnLabel} • Trafiono [{betDesc}]"
                : $"Wypadło {drawnLabel} • Obstawiono [{betDesc}]";

            VendingMachine.ShowCasinoResultBanner(
                stake,
                effectiveMult,
                payout,
                detailText,
                isAllIn,
                _machine.GetAvailableCasinoFunds());

            if (won)
            {
                string tierPrefix = multiplier >= 36 ? "JACKPOT x36!!"
                                  : multiplier >= 14 ? "MEGA WIN!!"
                                  : "WIN!";
                string target = _machine.CasinoPaymentMethod == PaymentMethod.Cash ? "do automatu" : "na konto";
                _machine.SetMessage($"[{methodLabel}{allInTag}] {tierPrefix} Wypadło {drawnLabel} [{betDesc}]. Wygrywasz +{payout:0.00} zł ({target})!", MessageType.Success);
            }
            else
            {
                string bustInfo = (!isAllIn && _machine.GetAvailableCasinoFunds() <= 0m) ? " (SALDO WYCZYSZCZONE!)" : "";
                _machine.SetMessage($"[{methodLabel}{allInTag}] PRZEGRANA{bustInfo} — wypadło {drawnLabel} [{betDesc}]. Strata -{stake:0.00} zł.", MessageType.Error);
            }
        }

        private static string GetColorName(int number)
        {
            if (number == 0) return "ZIELONE";
            return RedNumbers.Contains(number) ? "CZERWONE" : "CZARNE";
        }
    }

    public class AtmCardState : State
    {
        public AtmCardState(VendingMachine machine) : base(machine) { }
        public override string Name => "Wpłatomat / Bankomat (Sesja karty)";

        public override void PrintMenu()
        {
            VendingMachine.WriteColored(" USŁUGI KARTY:\n", ConsoleColor.Yellow);
            Console.WriteLine("   [1] Włóż banknoty z portfela do podajnika (wpłatomat)");
            if (_machine.CurrentBalance > 0)
            {
                VendingMachine.WriteColored($"   [2] ZAKSIĘGUJ WPŁATĘ {_machine.CurrentBalance:0.00} zł NA KONTO (wymagany PIN)\n", ConsoleColor.Green);
            }
            else
            {
                Console.WriteLine("   [3] Wypłata gotówki z konta do portfela (bankomat — bez limitu kasetki)");
            }
            Console.WriteLine("   [4] Zakończ i wróć do automatu");
        }

        public override bool HandleInput(string choice)
        {
            switch (choice.Trim())
            {
                case "1":
                    Console.Write($" Kwota banknotów z portfela (masz {_machine.UserWallet:0.00} zł): ");
                    if (decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out decimal amount))
                        InsertMoney(amount);
                    else
                        _machine.SetMessage("Nieprawidłowa kwota.", MessageType.Error);
                    return true;
                case "2":
                    ConfirmDeposit();
                    return true;
                case "3":
                    if (_machine.CurrentBalance > 0)
                    {
                        _machine.SetMessage("Najpierw zatwierdź [2] lub anuluj [4] włożone banknoty.", MessageType.Warning);
                        return true;
                    }
                    Console.Write(" Kwota wypłaty (zł): ");
                    if (decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out decimal withd))
                        WithdrawFromAccount(withd);
                    else
                        _machine.SetMessage("Nieprawidłowa kwota.", MessageType.Error);
                    return true;
                case "4":
                    Cancel();
                    return true;
                default:
                    _machine.SetMessage("Nieznana opcja.", MessageType.Warning);
                    return true;
            }
        }

        public override void InsertMoney(decimal amount)
        {
            if (amount < 0.01m || Math.Round(amount, 2) != amount)
            {
                _machine.SetMessage("Podaj poprawną kwotę (minimum 0,01 zł).", MessageType.Error);
                return;
            }

            if (amount > _machine.UserWallet)
            {
                _machine.SetMessage($"Nie masz tyle gotówki w portfelu (masz: {_machine.UserWallet:0.00} zł).", MessageType.Error);
                return;
            }

            _machine.UserWallet -= amount;
            _machine.CurrentBalance += amount;
            _machine.SetMessage($"Włożono {amount:0.00} zł do podajnika. Kliknij [2], aby zaksięgować na koncie.", MessageType.Success);
        }

        public override void ConfirmDeposit()
        {
            if (_machine.CurrentBalance <= 0)
            {
                _machine.SetMessage("Najpierw włóż gotówkę z portfela do podajnika [1].", MessageType.Warning);
                return;
            }

            if (!_machine.AuthorizeCardPin(_machine.CurrentBalance))
                return;

            decimal deposited = _machine.CurrentBalance;
            _machine.CurrentBalance = 0;
            _machine.CardAccountBalance += deposited;
            _machine.DepositToCashBox(deposited);
            _machine.ActivePaymentMethod = PaymentMethod.None;
            _machine.SaveState();

            _machine.LastTransactionSummary = $"WPŁATA NA KONTO: +{deposited:0.00} zł | Nowe saldo: {_machine.CardAccountBalance:0.00} zł";
            _machine.SetMessage($"Zaksięgowano wpłatę {deposited:0.00} zł na konto! Wysłać SMS?", MessageType.Success);
            _machine.ChangeState(new ReceiptState(_machine));
        }

        public override void WithdrawFromAccount(decimal amount)
        {
            if (amount < 0.01m || Math.Round(amount, 2) != amount)
            {
                _machine.SetMessage("Podaj poprawną kwotę wypłaty.", MessageType.Error);
                return;
            }

            if (!_machine.AuthorizeCardPin(amount))
                return;

            if (amount > _machine.CardAccountBalance)
            {
                _machine.SetMessage($"Brak środków na koncie (saldo: {_machine.CardAccountBalance:0.00} zł).", MessageType.Error);
                return;
            }

            _machine.CardAccountBalance -= amount;
            _machine.WithdrawFromCashBox(amount);
            _machine.UserWallet += amount;
            _machine.ActivePaymentMethod = PaymentMethod.None;
            _machine.SaveState();

            _machine.LastTransactionSummary = $"WYPŁATA Z KONTA: -{amount:0.00} zł | Pozostałe saldo: {_machine.CardAccountBalance:0.00} zł";
            _machine.SetMessage($"Wypłacono {amount:0.00} zł do portfela! Wysłać potwierdzenie SMS?", MessageType.Success);
            _machine.ChangeState(new ReceiptState(_machine));
        }

        public override void Cancel()
        {
            decimal returned = _machine.CurrentBalance;
            _machine.CurrentBalance = 0;
            _machine.UserWallet += returned;
            _machine.ActivePaymentMethod = PaymentMethod.None;

            string msg = returned > 0
                ? $"Zakończono sesję karty i zwrócono {returned:0.00} zł do portfela."
                : "Zakończono sesję karty.";
            _machine.SetMessage(msg, MessageType.Info);
            _machine.ChangeState(new ReadyState(_machine));
        }
    }

    public class AgeVerificationState : State
    {
        public AgeVerificationState(VendingMachine machine) : base(machine) { }
        public override string Name => $"Weryfikacja wieku (KYC {_machine.LegalAgeLimit}+)";

        public override void PrintMenu()
        {
            VendingMachine.WriteColored($" WYMAGANE POTWIERDZENIE PEŁNOLETNOŚCI ({_machine.LegalAgeLimit}+):\n", ConsoleColor.Red);
            Console.WriteLine($"   [PESEL] Wpisz bezpośrednio swój {_machine.PeselLength}-cyfrowy numer PESEL");
            if (_machine.ActivePaymentMethod == PaymentMethod.Card || _machine.ActivePaymentMethod == PaymentMethod.Blik || _machine.PendingGame != PendingGameAfterKyc.None)
            {
                VendingMachine.WriteColored("   [2]     Potwierdź wiek automatycznie przez bank (Karta / BLIK)\n", ConsoleColor.Green);
            }
            Console.WriteLine("   [3]     Wróć do menu głównego");
        }

        public override bool HandleInput(string choice)
        {
            string input = new string((choice ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray());

            if (input == "2" && (_machine.ActivePaymentMethod == PaymentMethod.Card || _machine.ActivePaymentMethod == PaymentMethod.Blik || _machine.PendingGame != PendingGameAfterKyc.None))
            {
                VerifyAgeByBank();
                return true;
            }

            if (input == "3")
            {
                _machine.ActivePaymentMethod = PaymentMethod.None;
                _machine.PendingGame = PendingGameAfterKyc.None;
                _machine.SetMessage("Anulowano weryfikację wieku. Powrót do automatu.", MessageType.Info);
                _machine.ChangeState(new ReadyState(_machine));
                return true;
            }

            if (input.All(char.IsDigit) && input.Length > 0)
            {
                VerifyAgeByPesel(input);
                return true;
            }

            _machine.SetMessage($"Wpisz {_machine.PeselLength}-cyfrowy numer PESEL, [2] (KYC Bankowe) albo [3], aby wrócić.", MessageType.Warning);
            return true;
        }

        public override void VerifyAgeByPesel(string pesel)
        {
            string clean = pesel.Trim();
            if (!TryExtractBirthDateFromPesel(clean, out DateTime birthDate))
            {
                _machine.SetMessage($"Niepoprawny numer PESEL (odczytano {clean.Length} cyfr — wymagane {_machine.PeselLength} oraz poprawna data i suma kontrolna).", MessageType.Error);
                return;
            }

            int age = CalculateAge(birthDate, DateTime.Today);
            if (age < _machine.LegalAgeLimit)
            {
                _machine.ActivePaymentMethod = PaymentMethod.None;
                _machine.PendingGame = PendingGameAfterKyc.None;
                _machine.SetMessage($"ODMOWA DOSTĘPU (KYC): Wykryto wiek {age} lat (ur. {birthDate:dd.MM.yyyy}). Wymagane {_machine.LegalAgeLimit}+!", MessageType.Error);
                _machine.ChangeState(new ReadyState(_machine));
                return;
            }

            _machine.IsAgeVerified = true;
            _machine.VerifiedCustomerInfo = $"PESEL OK ({age} lat)";
            ContinueAfterKyc();
        }

        public override void VerifyAgeByBank()
        {
            if (!_machine.IsCardHolderAdult)
            {
                _machine.ActivePaymentMethod = PaymentMethod.None;
                _machine.PendingGame = PendingGameAfterKyc.None;
                _machine.SetMessage("ODMOWA DOSTĘPU (KYC): Konto należy do osoby niepełnoletniej.", MessageType.Error);
                _machine.ChangeState(new ReadyState(_machine));
                return;
            }

            _machine.IsAgeVerified = true;
            _machine.VerifiedCustomerInfo = $"KYC Bankowe ({_machine.LegalAgeLimit}+ OK)";
            ContinueAfterKyc();
        }

        private void ContinueAfterKyc()
        {
            if (_machine.PendingGame == PendingGameAfterKyc.Roulette)
            {
                _machine.PendingGame = PendingGameAfterKyc.None;
                if (_machine.CurrentBalance <= 0 && _machine.CasinoPaymentMethod == PaymentMethod.Cash)
                    _machine.CasinoPaymentMethod = PaymentMethod.Card;
                _machine.SetMessage($"Wiek potwierdzony ({_machine.VerifiedCustomerInfo}). Witaj przy stole ruletki!", MessageType.Success);
                _machine.ChangeState(new RouletteState(_machine));
                return;
            }

            if (_machine.PendingGame == PendingGameAfterKyc.SlotMachine)
            {
                _machine.PendingGame = PendingGameAfterKyc.None;
                if (_machine.CurrentBalance <= 0 && _machine.CasinoPaymentMethod == PaymentMethod.Cash)
                    _machine.CasinoPaymentMethod = PaymentMethod.Card;
                _machine.SetMessage($"Wiek potwierdzony ({_machine.VerifiedCustomerInfo}). Witaj przy jednorękim bandycie!", MessageType.Success);
                _machine.ChangeState(new SlotMachineState(_machine));
                return;
            }

            if (_machine.PendingGame == PendingGameAfterKyc.Blackjack)
            {
                _machine.PendingGame = PendingGameAfterKyc.None;
                if (_machine.CurrentBalance <= 0 && _machine.CasinoPaymentMethod == PaymentMethod.Cash)
                    _machine.CasinoPaymentMethod = PaymentMethod.Card;
                _machine.SetMessage($"Wiek potwierdzony ({_machine.VerifiedCustomerInfo}). Witaj przy stole Blackjack 21!", MessageType.Success);
                _machine.ChangeState(new BlackjackState(_machine));
                return;
            }

            if (_machine.ActivePaymentMethod == PaymentMethod.Blik)
            {
                _machine.SetMessage($"Wiek potwierdzony ({_machine.VerifiedCustomerInfo}). Podaj kod BLIK.", MessageType.Success);
                _machine.ChangeState(new BlikPaymentState(_machine));
            }
            else if (_machine.ActivePaymentMethod == PaymentMethod.Card)
            {
                _machine.SetMessage($"Wiek potwierdzony ({_machine.VerifiedCustomerInfo}). Zatwierdź płatność kartą (PIN).", MessageType.Success);
                _machine.ChangeState(new CardPaymentState(_machine));
            }
            else
            {
                _machine.ChangeState(new DispensingState(_machine));
                _machine.Dispense();
            }
        }

        private bool TryExtractBirthDateFromPesel(string pesel, out DateTime birthDate)
        {
            birthDate = default;
            if (pesel.Length != _machine.PeselLength || !pesel.All(char.IsDigit))
                return false;

            int[] weights = { 1, 3, 7, 9, 1, 3, 7, 9, 1, 3 };
            int sum = 0;
            for (int i = 0; i < 10; i++)
                sum += (pesel[i] - '0') * weights[i];

            int controlDigit = (10 - (sum % 10)) % 10;
            if (controlDigit != (pesel[10] - '0'))
                return false;

            int yearPart = int.Parse(pesel.Substring(0, 2));
            int monthPart = int.Parse(pesel.Substring(2, 2));
            int day = int.Parse(pesel.Substring(4, 2));

            int year;
            int month;

            if (monthPart >= 1 && monthPart <= 12)
            {
                year = 1900 + yearPart;
                month = monthPart;
            }
            else if (monthPart >= 21 && monthPart <= 32)
            {
                year = 2000 + yearPart;
                month = monthPart - 20;
            }
            else if (monthPart >= 81 && monthPart <= 92)
            {
                year = 1800 + yearPart;
                month = monthPart - 80;
            }
            else
            {
                return false;
            }

            return DateTime.TryParseExact(
                $"{year:D4}-{month:D2}-{day:D2}",
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out birthDate);
        }

        private static int CalculateAge(DateTime birthDate, DateTime today)
        {
            int age = today.Year - birthDate.Year;
            if (birthDate.Date > today.AddYears(-age))
                age--;
            return age;
        }
    }

    public class CardPaymentState : State
    {
        public CardPaymentState(VendingMachine machine) : base(machine) { }
        public override string Name => "Autoryzacja płatności kartą (PIN)";

        public override void PrintMenu()
        {
            VendingMachine.WriteColored($" PŁATNOŚĆ KARTĄ — DO ZAPŁATY: {_machine.GetCartTotal():0.00} zł\n", ConsoleColor.Yellow);
            Console.WriteLine("   [1] Zatwierdź transakcję kodem PIN karty");
            Console.WriteLine("   [2] Wróć do koszyka");
        }

        public override bool HandleInput(string choice)
        {
            switch (choice.Trim())
            {
                case "1":
                    decimal total = _machine.GetCartTotal();
                    if (_machine.CardAccountBalance < total)
                    {
                        _machine.SetMessage("Brak środków na koncie karty.", MessageType.Error);
                        return true;
                    }

                    if (!_machine.AuthorizeCardPin(total))
                        return true;

                    _machine.ChangeState(new DispensingState(_machine));
                    _machine.Dispense();
                    return true;

                case "2":
                    _machine.ActivePaymentMethod = PaymentMethod.None;
                    _machine.SetMessage("Powrót do koszyka.", MessageType.Info);
                    _machine.ChangeState(new ReadyState(_machine));
                    return true;

                default:
                    _machine.SetMessage("Nieznana opcja.", MessageType.Warning);
                    return true;
            }
        }
    }

    public class BlikPaymentState : State
    {
        public BlikPaymentState(VendingMachine machine) : base(machine) { }
        public override string Name => "Autoryzacja płatności BLIK";

        public override void PrintMenu()
        {
            VendingMachine.WriteColored($" PŁATNOŚĆ BLIK — DO ZAPŁATY: {_machine.GetCartTotal():0.00} zł\n", ConsoleColor.Yellow);
            Console.WriteLine($"   [1] Podaj {_machine.BlikCodeLength}-cyfrowy kod BLIK (z dowolnego konta)");
            Console.WriteLine("   [2] Wróć do koszyka");
        }

        public override bool HandleInput(string choice)
        {
            switch (choice.Trim())
            {
                case "1":
                    decimal total = _machine.GetCartTotal();

                    if (!_machine.AuthorizeBlikCode(total))
                        return true;

                    _machine.ChangeState(new DispensingState(_machine));
                    _machine.Dispense();
                    return true;

                case "2":
                    _machine.ActivePaymentMethod = PaymentMethod.None;
                    _machine.SetMessage("Powrót do koszyka.", MessageType.Info);
                    _machine.ChangeState(new ReadyState(_machine));
                    return true;

                default:
                    _machine.SetMessage("Nieznana opcja.", MessageType.Warning);
                    return true;
            }
        }
    }

    public class DispensingState : State
    {
        public DispensingState(VendingMachine machine) : base(machine) { }
        public override string Name => "Wydawanie napojów";

        public override void PrintMenu() { }
        public override bool HandleInput(string choice) => true;

        public override void Dispense()
        {
            if (_machine.CartRequiresAgeVerification() && !_machine.IsAgeVerified)
            {
                _machine.SetMessage("Błąd bezpieczeństwa: brak weryfikacji wieku KYC.", MessageType.Error);
                _machine.ChangeState(new AgeVerificationState(_machine));
                return;
            }

            foreach (var item in _machine.Cart)
            {
                var prod = _machine.GetProduct(item.Key);
                if (prod == null || prod.Quantity < item.Value)
                {
                    _machine.SetMessage("Błąd: Jeden z produktów nie jest już dostępny.", MessageType.Error);
                    _machine.ChangeState(new ReadyState(_machine));
                    return;
                }
            }

            decimal total = _machine.GetCartTotal();
            int pointsCost = _machine.GetCartPointsCost();
            var purchasedNames = new List<string>();

            foreach (var item in _machine.Cart)
            {
                var prod = _machine.GetProduct(item.Key)!;
                prod.Quantity -= item.Value;
                purchasedNames.Add($"{prod.Name} x{item.Value}");
            }

            string purchasedList = string.Join(", ", purchasedNames);
            string vipEarnedNote = "";

            if (_machine.ActivePaymentMethod == PaymentMethod.VipPoints && _machine.ActiveVip != null)
            {
                _machine.ActiveVip.Points -= pointsCost;
                _machine.LastTransactionSummary = $"ZAKUP (PUNKTY VIP): {purchasedList} | Wykorzystano: {pointsCost} pkt";
                _machine.SetMessage($"Odebrano za punkty VIP (-{pointsCost} pkt): {purchasedList}!", MessageType.Success);
            }
            else
            {
                if (_machine.ActiveVip != null)
                {
                    int earned = _machine.CalculateEarnedPoints(total);
                    _machine.ActiveVip.Points += earned;
                    _machine.ActiveVip.TotalSpent += total;
                    string hhTag = _machine.IsHappyHourActive ? $" HH x{_machine.HappyHourPointsMultiplier}" : "";
                    vipEarnedNote = $" [+{earned} pkt VIP{hhTag}]";
                }

                if (_machine.ActivePaymentMethod == PaymentMethod.Cash)
                {
                    decimal paid = _machine.CurrentBalance;
                    decimal change = paid - total;

                    _machine.DepositToCashBox(paid);
                    _machine.WithdrawFromCashBox(change);
                    _machine.CashRevenue += total;
                    _machine.CurrentBalance = 0;
                    _machine.UserWallet += change;

                    _machine.LastTransactionSummary = $"ZAKUP (GOTÓWKA): {purchasedList} | Razem: {total:0.00} zł | Reszta: {change:0.00} zł{vipEarnedNote}";
                    _machine.SetMessage(change > 0
                        ? $"Wydano: {purchasedList} + reszta {change:0.00} zł!{vipEarnedNote}"
                        : $"Wydano: {purchasedList}!{vipEarnedNote}", MessageType.Success);
                }
                else if (_machine.ActivePaymentMethod == PaymentMethod.Blik)
                {
                    _machine.DigitalRevenue += total;
                    _machine.OperatorTreasuryNet += total;

                    _machine.LastTransactionSummary = $"ZAKUP (BLIK): {purchasedList} | Razem: {total:0.00} zł{vipEarnedNote}";
                    _machine.SetMessage($"Płatność (BLIK) przyjęta! Wydano: {purchasedList}.{vipEarnedNote}", MessageType.Success);
                }
                else
                {
                    _machine.CardAccountBalance -= total;
                    _machine.DigitalRevenue += total;
                    _machine.OperatorTreasuryNet += total;

                    _machine.LastTransactionSummary = $"ZAKUP (KARTA): {purchasedList} | Razem: {total:0.00} zł{vipEarnedNote}";
                    _machine.SetMessage($"Płatność (KARTA) przyjęta! Wydano: {purchasedList}.{vipEarnedNote}", MessageType.Success);
                }
            }

            string happyHourNote = _machine.RegisterCompletedPurchase();
            _machine.ResetSession();
            _machine.SaveState();

            if (_machine.ActiveVip != null)
            {
                _machine.SetMessage($"{_machine.LastMessage}{happyHourNote} (Auto e-paragon na {_machine.ActiveVip.PhoneNumber}).", MessageType.Success);
                if (!_machine.HasAnyStock())
                {
                    _machine.SetMessage(_machine.LastMessage + " (Uwaga: wyprzedano wszystkie napoje).", MessageType.Warning);
                }
                _machine.ChangeState(new ReadyState(_machine));
                return;
            }

            _machine.SetMessage($"{_machine.LastMessage}{happyHourNote} Wysłać e-paragon SMS?", MessageType.Success);
            _machine.ChangeState(new ReceiptState(_machine));
        }
    }

    public class ReceiptState : State
    {
        public ReceiptState(VendingMachine machine) : base(machine) { }
        public override string Name => "E-paragon / potwierdzenie SMS";

        public override void PrintMenu()
        {
            VendingMachine.WriteColored(" POTWIERDZENIE TRANSAKCJI:\n", ConsoleColor.Yellow);
            Console.WriteLine($"   [1] Podaj numer telefonu ({_machine.PhoneDigitsLength} cyfr), aby wysłać e-paragon SMS");
            Console.WriteLine("   [2] Pomiń i zakończ");
        }

        public override bool HandleInput(string choice)
        {
            switch (choice.Trim())
            {
                case "1":
                    Console.Write($" Numer telefonu ({_machine.PhoneDigitsLength} cyfr): ");
                    SendReceipt(Console.ReadLine() ?? "");
                    return true;
                case "2":
                    SkipReceipt();
                    return true;
                default:
                    _machine.SetMessage("Wybierz [1] lub [2].", MessageType.Warning);
                    return true;
            }
        }

        public override void SendReceipt(string phoneNumber)
        {
            string digits = new string(phoneNumber.Where(char.IsDigit).ToArray());
            if (digits.Length != _machine.PhoneDigitsLength)
            {
                _machine.SetMessage($"Niepoprawny numer — wpisz dokładnie {_machine.PhoneDigitsLength} cyfr.", MessageType.Error);
                return;
            }

            _machine.SetMessage($"Wysłano SMS na {digits}: [{_machine.LastTransactionSummary} | {DateTime.Now:dd.MM.yyyy HH:mm}].", MessageType.Success);
            FinishReceipt();
        }

        public override void SkipReceipt()
        {
            _machine.SetMessage("Zakończono transakcję. Zapraszamy ponownie!", MessageType.Info);
            FinishReceipt();
        }

        private void FinishReceipt()
        {
            if (!_machine.HasAnyStock())
            {
                _machine.SetMessage(_machine.LastMessage + " (Uwaga: wyprzedano wszystkie napoje).", MessageType.Warning);
            }
            _machine.ChangeState(new ReadyState(_machine));
        }
    }

    public class OutOfOrderState : State
    {
        public OutOfOrderState(VendingMachine machine) : base(machine) { }
        public override string Name => "AWARIA URZĄDZENIA (Nieczynne)";
        public override ConsoleColor StateColor => ConsoleColor.Red;

        public override void PrintMenu()
        {
            VendingMachine.WriteColored(" URZĄDZENIE ZABLOKOWANE:\n", ConsoleColor.Red);
            Console.WriteLine("   [S] Tryb serwisowy (naprawa i odblokowanie)");
            Console.WriteLine("   [0] Zamknij program");
        }

        public override bool HandleInput(string choice)
        {
            switch (choice.Trim().ToUpperInvariant())
            {
                case "S":
                case "9":
                    Console.Write(" Kod serwisowy: ");
                    EnterMaintenance(Console.ReadLine() ?? "");
                    return true;
                case "0":
                    _machine.SaveState();
                    return false;
                default:
                    _machine.SetMessage("Urządzenie nieczynne — wymagana interwencja serwisanta.", MessageType.Error);
                    return true;
            }
        }

        public override void EnterMaintenance(string pin)
        {
            if (pin == _machine.ServicePin)
            {
                _machine.SetMessage("Usunięto usterkę. Zalogowano do panelu serwisowego.", MessageType.Success);
                _machine.ChangeState(new MaintenanceState(_machine));
            }
            else
            {
                _machine.SetMessage("Błędny kod serwisowy.", MessageType.Error);
            }
        }
    }

    public class MaintenanceState : State
    {
        public MaintenanceState(VendingMachine machine) : base(machine) { }
        public override string Name => "TRYB SERWISOWY";
        public override ConsoleColor StateColor => ConsoleColor.Magenta;

        public override void PrintMenu()
        {
            string fileStatus = File.Exists(VendingMachine.SaveFilePath) ? "aktywny" : "brak pliku";
            VendingMachine.WriteColored($" RAPORT: Utarg gotówka: {_machine.CashRevenue:0.00} zł | Karta/BLIK: {_machine.DigitalRevenue:0.00} zł | VIP: {_machine.VipDatabase.Count} | Zapis: {fileStatus}\n", ConsoleColor.Magenta);
            Console.WriteLine("   [1] Uzupełnij zapas produktu (po numerze)");
            Console.WriteLine("   [2] Dodaj nowy produkt do automatu");
            Console.WriteLine("   [3] Rozlicz utarg i zsynchronizuj kasetkę z kontem operatora");
            Console.WriteLine($"   [4] Włącz natychmiast Happy Hour (-{_machine.HappyHourDiscountPercent}% + x{_machine.HappyHourPointsMultiplier} pkt VIP na {_machine.HappyHourDurationOrders} zakupy)");
            Console.WriteLine($"   [5] Zmień stawki VIP / Rabat (teraz: {_machine.PointsPerZlotyEarned} pkt/zł, {_machine.PointsPerZlotyRedeem} pkt=1zł, -{_machine.PromoDiscountPercent}%)");
            VendingMachine.WriteColored("   [6] RESET FABRYCZNY (wyczyść pamięć JSON i przywróć stan domyślny)\n", ConsoleColor.Red);
            Console.WriteLine("   [7] Zakończ serwis i wróć do pracy");
        }

        public override bool HandleInput(string choice)
        {
            switch (choice.Trim())
            {
                case "1":
                    Console.Write(" Numer produktu: ");
                    bool okCode = int.TryParse(Console.ReadLine(), out int code);
                    Console.Write(" Ilość sztuk do dodania: ");
                    bool okQtyAdd = int.TryParse(Console.ReadLine(), out int qty);
                    if (okCode && okQtyAdd)
                        Restock(code, qty);
                    else
                        _machine.SetMessage("Nieprawidłowy numer lub ilość.", MessageType.Error);
                    return true;
                case "2":
                    Console.Write(" Nazwa nowego produktu: ");
                    string newName = Console.ReadLine() ?? "";
                    Console.Write(" Cena (zł): ");
                    bool okPrice = decimal.TryParse((Console.ReadLine() ?? "").Replace('.', ','), out decimal price);
                    Console.Write(" Ilość sztuk: ");
                    bool okQty = int.TryParse(Console.ReadLine(), out int initQty);
                    Console.Write($" Czy produkt wymaga weryfikacji wieku {_machine.LegalAgeLimit}+? (T/N): ");
                    bool isAgeRestricted = (Console.ReadLine() ?? "").Trim().Equals("T", StringComparison.OrdinalIgnoreCase);

                    if (okPrice && okQty)
                        AddProduct(newName, price, initQty, isAgeRestricted);
                    else
                        _machine.SetMessage("Nieprawidłowe dane produktu.", MessageType.Error);
                    return true;
                case "3":
                    CollectRevenue();
                    return true;
                case "4":
                    _machine.ActivateHappyHour();
                    _machine.SetMessage($"Aktywowano HAPPY HOUR (-{_machine.HappyHourDiscountPercent}% na napoje + x{_machine.HappyHourPointsMultiplier} pkt VIP na kolejne {_machine.HappyHourDurationOrders} zakupy)!", MessageType.Success);
                    return true;
                case "5":
                    ConfigureRates();
                    return true;
                case "6":
                    Console.Write(" Czy na pewno zresetować pamięć, stan magazynu, utarg i konta VIP? (T/N): ");
                    if ((Console.ReadLine() ?? "").Trim().Equals("T", StringComparison.OrdinalIgnoreCase))
                    {
                        _machine.FactoryReset();
                        _machine.SetMessage("Wykonano RESET FABRYCZNY — przywrócono stan początkowy automatu.", MessageType.Success);
                    }
                    else
                    {
                        _machine.SetMessage("Anulowano reset fabryczny.", MessageType.Info);
                    }
                    return true;
                case "7":
                    ExitMaintenance();
                    return true;
                default:
                    _machine.SetMessage("Nieznana opcja serwisowa.", MessageType.Warning);
                    return true;
            }
        }

        private void ConfigureRates()
        {
            Console.WriteLine(" Co chcesz zmienić?");
            Console.WriteLine($"   [1] Punkty VIP za wydaną 1,00 zł (teraz: {_machine.PointsPerZlotyEarned} pkt)");
            Console.WriteLine($"   [2] Punkty VIP potrzebne na 1,00 zł rabatu (teraz: {_machine.PointsPerZlotyRedeem} pkt)");
            Console.WriteLine($"   [3] Koszt 1 Free Spinu w punktach VIP (teraz: {_machine.FreeSpinCostInPoints} pkt)");
            Console.WriteLine($"   [4] Rabat z kodu {_machine.PromoCode} w % (teraz: {_machine.PromoDiscountPercent}%)");
            Console.WriteLine($"   [5] Rabat Happy Hour w % (teraz: {_machine.HappyHourDiscountPercent}%)");
            Console.Write(" Wybór: ");
            string pick = (Console.ReadLine() ?? "").Trim();

            switch (pick)
            {
                case "1":
                    Console.Write(" Nowa liczba punktów za 1,00 zł: ");
                    if (int.TryParse(Console.ReadLine(), out int earned) && earned > 0)
                    {
                        _machine.PointsPerZlotyEarned = earned;
                        _machine.SaveState();
                        _machine.SetMessage($"Zmieniono stawkę naliczania na {earned} pkt VIP za 1,00 zł!", MessageType.Success);
                    }
                    else
                        _machine.SetMessage("Podaj dodatnią liczbę całkowitą.", MessageType.Error);
                    break;

                case "2":
                    Console.Write(" Nowa liczba punktów za 1,00 zł rabatu: ");
                    if (int.TryParse(Console.ReadLine(), out int redeem) && redeem > 0)
                    {
                        _machine.PointsPerZlotyRedeem = redeem;
                        _machine.SaveState();
                        _machine.SetMessage($"Zmieniono przelicznik odbioru na {redeem} pkt VIP = 1,00 zł!", MessageType.Success);
                    }
                    else
                        _machine.SetMessage("Podaj dodatnią liczbę całkowitą.", MessageType.Error);
                    break;

                case "3":
                    Console.Write(" Nowy koszt Free Spinu w punktach VIP: ");
                    if (int.TryParse(Console.ReadLine(), out int spinCost) && spinCost > 0)
                    {
                        _machine.FreeSpinCostInPoints = spinCost;
                        _machine.SaveState();
                        _machine.SetMessage($"Zmieniono koszt Free Spinu na {spinCost} pkt VIP!", MessageType.Success);
                    }
                    else
                        _machine.SetMessage("Podaj dodatnią liczbę całkowitą.", MessageType.Error);
                    break;

                case "4":
                    Console.Write($" Nowy procent rabatu dla kodu {_machine.PromoCode} (1–90): ");
                    if (int.TryParse(Console.ReadLine(), out int promoPct) && promoPct >= 1 && promoPct <= 90)
                    {
                        _machine.PromoDiscountRate = promoPct / 100m;
                        _machine.SaveState();
                        _machine.SetMessage($"Zmieniono rabat kodu {_machine.PromoCode} na -{promoPct}%!", MessageType.Success);
                    }
                    else
                        _machine.SetMessage("Podaj wartość z zakresu 1–90%.", MessageType.Error);
                    break;

                case "5":
                    Console.Write(" Nowy procent rabatu Happy Hour (1–90): ");
                    if (int.TryParse(Console.ReadLine(), out int hhPct) && hhPct >= 1 && hhPct <= 90)
                    {
                        _machine.HappyHourDiscountRate = hhPct / 100m;
                        _machine.SaveState();
                        _machine.SetMessage($"Zmieniono rabat Happy Hour na -{hhPct}%!", MessageType.Success);
                    }
                    else
                        _machine.SetMessage("Podaj wartość z zakresu 1–90%.", MessageType.Error);
                    break;

                default:
                    _machine.SetMessage("Anulowano zmianę stawek.", MessageType.Warning);
                    break;
            }
        }

        public override void Restock(int code, int quantity)
        {
            var prod = _machine.GetProduct(code);
            if (prod == null)
            {
                _machine.SetMessage($"Produkt o numerze [{code}] nie istnieje.", MessageType.Error);
                return;
            }
            if (quantity <= 0)
            {
                _machine.SetMessage("Ilość musi być dodatnia.", MessageType.Error);
                return;
            }

            prod.Quantity += quantity;
            _machine.SaveState();
            _machine.SetMessage($"Dodano {quantity} szt. do [{prod.Code}] {prod.Name}. Stan: {prod.Quantity} szt.", MessageType.Success);
        }

        public override void AddProduct(string productName, decimal price, int quantity, bool isAgeRestricted)
        {
            string key = productName.Trim();
            if (string.IsNullOrWhiteSpace(key) || _machine.Inventory.Any(p => p.Name.Equals(key, StringComparison.OrdinalIgnoreCase)))
            {
                _machine.SetMessage("Nazwa jest pusta lub taki produkt już istnieje.", MessageType.Error);
                return;
            }
            if (price <= 0 || quantity < 0)
            {
                _machine.SetMessage("Nieprawidłowa cena lub ilość.", MessageType.Error);
                return;
            }

            int nextCode = _machine.Inventory.Count > 0 ? _machine.Inventory.Max(p => p.Code) + 1 : 1;
            _machine.Inventory.Add(new Product(nextCode, key, price, quantity, isAgeRestricted));
            _machine.SaveState();
            string tag = isAgeRestricted ? $" [{_machine.LegalAgeLimit}+]" : "";
            _machine.SetMessage($"Dodano [{nextCode}] '{key}{tag}' ({price:0.00} zł, {quantity} szt.).", MessageType.Success);
        }

        public override void CollectRevenue()
        {
            decimal cashRev = _machine.CashRevenue;
            decimal digRev = _machine.DigitalRevenue;
            decimal netTreasury = _machine.OperatorTreasuryNet;

            _machine.CashRevenue = 0;
            _machine.DigitalRevenue = 0;
            _machine.OperatorTreasuryNet = 0;
            _machine.CashBox = _machine.DefaultCashBoxFloat;
            _machine.SaveState();

            _machine.SetMessage($"Rozliczono sprzedaż (gotówka: {cashRev:0.00} zł, karta/BLIK: {digRev:0.00} zł, bilans konta operatora: {netTreasury:+0.00;-0.00;0.00} zł).", MessageType.Success);
        }

        public override void ExitMaintenance()
        {
            _machine.SaveState();
            _machine.SetMessage("Zakończono serwis. Urządzenie gotowe do pracy.", MessageType.Success);
            _machine.ChangeState(new ReadyState(_machine));
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            VendingMachine automat = new VendingMachine();
            bool running = true;

            while (running)
            {
                automat.RenderScreen();
                string choice = Console.ReadLine() ?? "";
                running = automat.HandleInput(choice);
            }
        }
    }
}