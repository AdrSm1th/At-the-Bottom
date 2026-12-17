using At_the_Bottom.Models;
using At_the_Bottom.Services;
using ReactiveUI;
using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Concurrency;
using System.Reactive.Linq;

namespace At_the_Bottom.ViewModels
{
    public class GameViewModel : ReactiveObject
    {
        private Level level = null!;
        public Level Level
        {
            get => level;
            private set => this.RaiseAndSetIfChanged(
                ref level, value);
        }

        public ObservableCollection<TileViewModel> Tiles { get; }

        public int TileSize { get; } = 32;
        private readonly ObservableAsPropertyHelper<double>
            canvasWidth;
        public double CanvasWidth => canvasWidth.Value;

        private readonly ObservableAsPropertyHelper<double>
            canvasHeight;
        public double CanvasHeight => canvasHeight.Value;

        public Player Player { get; }
        public ObservableCollection<EntityViewModel> Entities { get; }
        public EntityViewModel PlayerViewModel { get; }

        private bool isShopOpen;

        public bool IsShopOpen
        {
            get => isShopOpen;
            private set => this.RaiseAndSetIfChanged(
                ref isShopOpen, value);    
        }

        private string shopMessage = "";

        public string ShopMessage
        {
            get => shopMessage;
            private set => this.RaiseAndSetIfChanged(ref shopMessage, value);                                                                       
        }

        private FogOfWar? fogOfWar;
        public int ShopPotionPrice => Player.PotionPrice;

        public int ShopPursePrice => Player.PursePrice;

        public int ShopTorchPrice => Player.TorchPrice;
        public int ShopSmokeBombPrice => Player.SmokeBombPrice;

        private int goldAtBattleStart;

        private bool isVictoryOpen;
        public bool IsVictoryOpen
        {
            get => isVictoryOpen;
            private set => this.RaiseAndSetIfChanged(ref isVictoryOpen, value);
        }

        private bool isBattleActionRunning;
        public bool IsBattleActionRunning
        {
            get => isBattleActionRunning;
            private set => this.RaiseAndSetIfChanged(
                ref isBattleActionRunning, value);
        }

        private VictoryResult? lastVictory;
        public VictoryResult? LastVictory
        {
            get => lastVictory;
            private set => this.RaiseAndSetIfChanged(ref lastVictory, value);
        }

        private bool isPlayerAttacking;

        public bool IsPlayerAttacking
        {
            get => isPlayerAttacking;
            private set => this.RaiseAndSetIfChanged(
                ref isPlayerAttacking, value);
        }

        private bool isEnemyAttacking;

        public bool IsEnemyAttacking
        {
            get => isEnemyAttacking;
            private set => this.RaiseAndSetIfChanged(
                ref isEnemyAttacking, value);
        }

        public ReactiveCommand<Unit, Unit> AttackCommand { get; }
        public ReactiveCommand<Unit, Unit> DefendCommand { get; }
        public ReactiveCommand<Unit, Unit> UsePotionCommand { get; }
        public ReactiveCommand<UpgradeType, Unit> UpgradeCommand { get; }
        public ReactiveCommand<Unit, Unit> BuyPotionCommand { get; }
        public ReactiveCommand<Unit, Unit> BuyPurseCommand { get; }
        public ReactiveCommand<Unit, Unit> BuyTorchCommand { get; }
        public ReactiveCommand<Unit, Unit> LeaveShopCommand { get; }
        public ReactiveCommand<Unit, Unit> ContinueAfterVictoryCommand { get; }
        public ReactiveCommand<Unit, Unit> UsePotionOnMapCommand { get; }
        public ReactiveCommand<Unit, Unit> BuySmokeBombCommand { get; }
        public ReactiveCommand<Unit, Unit> EscapeBattleCommand { get; }

        private bool isLevelUpOpen;
        public bool IsLevelUpOpen
        {
            get => isLevelUpOpen;
            private set => this.RaiseAndSetIfChanged(ref isLevelUpOpen, value);
        }

        private bool isInBattle = false;
        public bool IsInBattle
        {
            get => isInBattle;
            private set => this.RaiseAndSetIfChanged(
                ref isInBattle, value);
        }

        private BattleViewModel? currentBattle;
        public BattleViewModel? CurrentBattle
        {
            get => currentBattle;
            private set => this.RaiseAndSetIfChanged(ref currentBattle, value);
        }

        private bool isGameOver;
        public bool IsGameOver
        {
            get => isGameOver;
            private set => this.RaiseAndSetIfChanged(ref isGameOver, value);
        }

        private bool bossDefeated = false;
        public bool BossDefeated
        {
            get => bossDefeated;
            private set => this.RaiseAndSetIfChanged(ref bossDefeated, value);
        }

        private int floorNumber = 1;
        public int FloorNumber
        {
            get => floorNumber;
            private set => this.RaiseAndSetIfChanged(ref floorNumber, value);
        }

        private readonly BattleService battleService = new();
        private readonly MonsterMovementService monsterMovementService = new();
        private readonly SoundService soundService = new();
        private readonly UpgradeService upgradeService = new();
        public ObservableCollection<UpgradeOffer> UpgradeOffers
        {
            get;
        } = new();

        private const int BattleDelay = 450;
        public GameViewModel()
        {
            Level = new Level(24, 15);
            Tiles = [];
            Entities = [];
            Player = new Player(new Position(0, 0));
            PlayerViewModel = new EntityViewModel(Player, TileSize);
            LoadFloor(LevelFactory.GenerateRandomFloor(), FloorNumber);

            canvasWidth = this
                .WhenAnyValue(x => x.Level)
                .Select(level => (double)level.Width * TileSize)
                .ToProperty(
                    this,
                    x => x.CanvasWidth,
                    scheduler: ImmediateScheduler.Instance
                );

            canvasHeight = this
                .WhenAnyValue(x => x.Level)
                .Select(level => (double)level.Height * TileSize)
                .ToProperty(
                    this,
                    x => x.CanvasHeight,
                    scheduler: ImmediateScheduler.Instance
                );

            var canFight = this.WhenAnyValue(
                x => x.IsInBattle,
                x => x.CurrentBattle,
                x => x.IsBattleActionRunning,
                (inBattle, battle, running) =>
                    inBattle && battle != null && !running
            );

            AttackCommand = ReactiveCommand.CreateFromTask(
                () => RunBattleTurnAsync(
                    Attack,
                    animateAttack: true
                ),
                canFight
            );

            DefendCommand = ReactiveCommand.CreateFromTask(
                () => RunBattleTurnAsync(Defend, true),
                canFight
            );

            var hasUsablePotion = Player.WhenAnyValue(
                p => p.Health,
                p => p.MaxHealth,
                p => p.Potions,
                (health, maxHealth, potions) =>
                    health > 0 &&
                    health < maxHealth &&
                    potions > 0
            );

            var canUsePotion = canFight.CombineLatest(
                hasUsablePotion,
                (fight, potion) => fight && potion
            );

            UsePotionCommand = ReactiveCommand.CreateFromTask(
                () => RunBattleTurnAsync(UsePotion),
                canUsePotion
            );

            var canUpgrade = this
                .WhenAnyValue(x => x.IsLevelUpOpen)
                .CombineLatest(
                    Player.WhenAnyValue(p => p.UpgradePoints),
                    (isOpen, points) => isOpen && points > 0
                );

            UpgradeCommand = ReactiveCommand.Create<UpgradeType>(
                ApplyUpgrade,
                canUpgrade
            );

            var shopOpen = this.WhenAnyValue(x => x.IsShopOpen);

            var playerGold = Player.WhenAnyValue(p => p.Gold);

            var canBuyPotion = shopOpen.CombineLatest(
                playerGold,
                (open, gold) => open && gold >= ShopPotionPrice
            );

            var canBuyPurse = shopOpen.CombineLatest(
                playerGold,
                (open, gold) => open && gold >= ShopPursePrice
            );

            var canBuyTorch = shopOpen.CombineLatest(
                Player.WhenAnyValue(
                    p => p.Gold,
                    p => p.TorchForNextFloor,
                    (gold, hasTorch) =>
                        gold >= ShopTorchPrice && !hasTorch
                ),
                (open, available) => open && available
            );

            BuyPotionCommand = ReactiveCommand.Create(
                () => BuyItem(ShopItem.Potion),
                canBuyPotion
            );

            BuyPurseCommand = ReactiveCommand.Create(
                () => BuyItem(ShopItem.LockedPurse),
                canBuyPurse
            );

            BuyTorchCommand = ReactiveCommand.Create(
                () => BuyItem(ShopItem.Torch),
                canBuyTorch
            );

            LeaveShopCommand = ReactiveCommand.Create(
                LeaveShop,
                this.WhenAnyValue(x => x.IsShopOpen)
            );

            ContinueAfterVictoryCommand = ReactiveCommand.Create(
                ContinueAfterVictory,
                this.WhenAnyValue(x => x.IsVictoryOpen)
            );

            var canExplore = this.WhenAnyValue(
                x => x.IsInBattle,
                x => x.IsGameOver,
                x => x.IsShopOpen,
                x => x.IsVictoryOpen,
                x => x.IsLevelUpOpen,
                (battle, gameOver, shop, victory, levelUp) =>
                    !battle && !gameOver &&
                    !shop && !victory && !levelUp
            );

            var canUsePotionOnMap = canExplore.CombineLatest(
                hasUsablePotion,
                (explore, potion) => explore && potion
            );

            UsePotionOnMapCommand = ReactiveCommand.Create(
                UsePotionOnMap,
                canUsePotionOnMap
            );

            var canBuySmokeBomb = shopOpen.CombineLatest(
                playerGold,
                (open, gold) => open && gold >= ShopSmokeBombPrice
            );

            BuySmokeBombCommand = ReactiveCommand.Create(
                () => BuyItem(ShopItem.SmokeBomb),
                canBuySmokeBomb
            );

            var canEscape = canFight.CombineLatest(
                Player.WhenAnyValue(p => p.SmokeBombs),
                (fight, bombs) => fight && bombs > 0
            );

            EscapeBattleCommand = ReactiveCommand.Create(
                EscapeBattle,
                canEscape
            );
        }

        public bool MovePlayer(int dx, int dy)
        {

            if (IsGameOver || IsLevelUpOpen ||
                IsShopOpen || IsVictoryOpen || IsInBattle)
                return false;

            MoveMonsters();

            int x = Player.Position.X + dx;
            int y = Player.Position.Y + dy;

            if (!Level.IsWalkedble(x, y))
                return false;

            Entity? target = GetEntityAt(x, y);

            if (target is Monster monster)
            {
                StartBattle(monster);
                return false;
            }

            if (target != null)
                return false;

            Tile? tile = Level.GetTile(x, y);
            if (tile?.Type == TileType.Stairs)
            {
                if (!BossDefeated)
                    return false;

                ShopMessage = "Добро пожаловать в лавку странника!";
                IsShopOpen = true;

                return false;
            }

            soundService.Play("step");
            Player.Position = new Position(x, y);

            UpdateVisibility();

            return true;
        }

        public void StartBattle(Monster enemy)
        {
            goldAtBattleStart = Player.Gold;

            CurrentBattle = new BattleViewModel(Player, enemy);
            IsInBattle = true;
        }

        public void EndBattle()
        {
            IsInBattle = false;
            CurrentBattle = null;
        }

        private bool Attack(BattleViewModel battle)
        {
            soundService.Play("attack");

            if (battle.TryBlockAttack())
            {
                battle.ConsumeCounterAttack();
                return true;
            }

            int bonusDamage = battle.CounterAttackReady
                ? (Player.Damage + 1) / 2 + Player.CounterAttackBonus
                : 0;

            int damage = battleService.Attack(
                battle.Player,
                battle.Enemy,
                damageBonus: bonusDamage
            );

            if (battle.CounterAttackReady)
            {
                battle.AddLog("Каэль проводит контратаку!");
            }

            battle.AddLog(
                $"{Player.Name} наносит {damage} урона."
            );

            battle.ConsumeCounterAttack();

            return true;
        }

        private bool Defend(BattleViewModel battle)
        {
            battle.AddLog(
                $"{Player.Name} использует защиту."
            );

            soundService.Play("defend");

            return true;
        }

        private bool UsePotion(BattleViewModel battle)
        {
            int oldHealth = Player.Health;

            if (!Player.TryUsePotion())
                return false;

            int healed = Player.Health - oldHealth;

            battle.AddLog(
                $"{Player.Name} восстанавливает {healed} HP."
            );

            soundService.Play("potion");

            return true;
        }

        private void UsePotionOnMap()
        {
            if (IsInBattle || IsGameOver ||
                IsShopOpen || IsVictoryOpen ||
                IsLevelUpOpen || IsBattleActionRunning)
                return;

            if (!Player.TryUsePotion())
                return;

            soundService.Play("potion");

            MoveMonsters();
            UpdateVisibility();
        }

        private void EnemyTurn(
            BattleViewModel battle,
            bool playerDefending = false)
        {
            battle.ConsumeCounterAttack();

            switch (battle.CurrentIntent)
            {
                case EnemyIntent.NormalAttack:
                case EnemyIntent.HeavyAttack:
                    {
                        int multiplier =
                            battle.CurrentIntent == EnemyIntent.HeavyAttack ? 2 : 1;

                        int rageBonus = battle.IsEnraged
                            ? battle.Enemy.Damage * multiplier / 2
                            : 0;

                        int damage = battleService.Attack(
                            battle.Enemy,
                            battle.Player,
                            isDefending: playerDefending,
                            damageBonus: rageBonus,
                            damageMultiplier: multiplier
                        );

                        battle.AddLog(
                            $"{battle.Enemy.Name} наносит {damage} урона."
                        );

                        if (playerDefending && battle.Player.IsAlive)
                        {
                            battle.PrepareCounterAttack();
                            battle.AddLog("Контратака готова!");
                        }

                        break;
                    }

                case EnemyIntent.Rest:
                    // Противник пропускает ход
                    break;


                case EnemyIntent.Steal:
                    {
                        TryGoblinSteal(battle, playerDefending);
                        break;
                    }

                case EnemyIntent.BoneArmor:
                    battle.RestoreBoneArmor();
                    break;

                case EnemyIntent.Heal:
                    battle.HealBoss();
                    break;

            }

            if (!battle.Player.IsAlive)
            {
                IsGameOver = true;
                soundService.Play("death");
                EndBattle();
                return;
            }

            battle.AdvanceIntent();
        }

        private Entity? GetEntityAt(int x, int y)
        {
            foreach (var entityVM in Entities)
            {
                Entity entity = entityVM.Model;

                if (entity.Position.X == x &&
                    entity.Position.Y == y)
                {
                    return entity;
                }
            }

            return null;
        }


        private void WinBattle(Monster enemy)
        {
            soundService.Play("victory");
            var enemyVM = Entities.FirstOrDefault(
                e => ReferenceEquals(e.Model, enemy)
            );

            if (enemyVM == null)
                return;

            int stolenGold = Math.Max(
                0,
                goldAtBattleStart - Player.Gold
            );

            Entities.Remove(enemyVM);

            int rewardGold = Player.GetGoldReward(enemy.GoldReward);

            Player.AddRewards(
                enemy.ExperienceReward,
                rewardGold
            );

            if (enemy is Boss)
            {
                BossDefeated = true;
            }

            LastVictory = new VictoryResult(
                enemy.ExperienceReward,
                rewardGold,
                stolenGold
            );

            EndBattle();
            IsVictoryOpen = true;
        }

        private void ShowNextUpgrade()
        {
            UpgradeOffers.Clear();

            if (Player.UpgradePoints <= 0)
            {
                IsLevelUpOpen = false;
                return;
            }

            foreach (var offer in upgradeService.GenerateOffers())
            {
                UpgradeOffers.Add(offer);
            }

            IsLevelUpOpen = true;
        }
        private void ApplyUpgrade(UpgradeType type)
        {
            if (!IsLevelUpOpen)
                return;

            UpgradeOffer? offer = UpgradeOffers
                .FirstOrDefault(o => o.Type == type);

            if (offer == null)
                return;

            if (!Player.TryUpgrade(offer.Type, offer.Amount))
                return;

            ShowNextUpgrade();
        }

        private void GoToNextFloor()
        {
            int nextFloor = FloorNumber + 1;

            int monsterCountNext = Math.Min(
                3 + (nextFloor - 1) / 2, 8);

            GeneratedFloor generated =
                LevelFactory.GenerateRandomFloor(monsterCount : monsterCountNext);

            LoadFloor(generated, nextFloor);

            FloorNumber = nextFloor;
        }

        private void LoadFloor(GeneratedFloor generated, int floor)
        {
            Level = generated.Level;

            Player.EnterFloor();

            Tiles.Clear();

            for (int x = 0; x < Level.Width; x++)
            {
                for (int y = 0; y < Level.Height; y++)
                {
                    Tile? tile = Level.GetTile(x, y);

                    if (tile != null)
                        Tiles.Add(new TileViewModel(tile, TileSize));
                }
            }

            Entities.Clear();

            Player.Position = generated.PlayerSpawn;

            Entities.Add(PlayerViewModel);

            foreach (Position pos in generated.MonsterSpawns)
            {
                Monster monster = MonsterFactory.CreateRandom(pos, floor);

                Entities.Add(
                    new EntityViewModel(monster, TileSize)
                );
            }

            Boss boss = new(generated.BossSpawn, floor);

            Entities.Add(
                new EntityViewModel(boss, TileSize)
            );

            BossDefeated = false;

            int visibilityRadius = Player.TorchActive ? 5 : 2;

            fogOfWar = new FogOfWar(Level, visibilityRadius);
            UpdateVisibility();
        }

        private void BuyItem(ShopItem item)
        {
            if (!IsShopOpen)
                return;

            if (item == ShopItem.Torch &&
                Player.TorchForNextFloor)
            {
                ShopMessage = "У тебя уже есть факел на следующий этаж!";
                return;
            }

            if (!Player.TryBuy(item))
            {
                ShopMessage = "Недостаточно золота!";
                return;
            }

            ShopMessage = item switch
            {
                ShopItem.Potion =>
                    "Куплено зелье лечения!",

                ShopItem.LockedPurse =>
                    "Кошелёк куплен! Добавлено 3 заряда защиты.",

                ShopItem.Torch =>
                    "Факел куплен! Он пригодится на следующем этаже.",

                ShopItem.SmokeBomb =>
                    "Куплена дымовая граната!",

                _ => ""
            };
        }

        private void LeaveShop()
        {
            if (!IsShopOpen)
                return;

            IsShopOpen = false;
            GoToNextFloor();
        }
        private void UpdateVisibility()
        {
            if (fogOfWar == null)
                return;

            fogOfWar.Update(Player.Position);

            foreach (EntityViewModel entityVM in Entities)
            {
                Entity entity = entityVM.Model;

                if (ReferenceEquals(entity, Player))
                {
                    entityVM.SetVisible(true);
                    continue;
                }

                Tile? tile = Level.GetTile(
                    entity.Position.X,
                    entity.Position.Y
                );

                entityVM.SetVisible(tile?.IsVisible == true);
            }
        }


        private void TryGoblinSteal(
            BattleViewModel battle,
            bool isDefending)
        {
            // Только гоблины умеют воровать
            if (battle.Enemy.Symbol != 'g')
                return;

            if (!Player.IsAlive || Player.Gold <= 0)
                return;

            if (Player.Gold <= 0)
            {
                battle.AddLog(
                    "Гоблин обыскал Каэля и пожалел его."
                );
                return;
            }

            // Пытаемся украсть от 1 до 10 золотых😈😈😈😈😈😈
            int amount = Random.Shared.Next(5, 16);

            // Защита уменьшает кражу
            if (isDefending)
                amount /= 2;

            if (Player.TryBlockTheft())
            {
                battle.AddLog(
                    "Гоблин попытался украсть золото, но кошелёк оказался заперт!"
                );

                return;
            }

            int stolen = Player.LoseGold(amount);

            if (stolen > 0)
            {
                battle.AddLog(
                    $"Гоблин украл {stolen} золотых!"
                );

            }
        }

        private void ContinueAfterVictory()
        {
            if (!IsVictoryOpen)
                return;

            IsVictoryOpen = false;

            ShowNextUpgrade();
        }

        private bool CanMonsterSeePlayer(Monster monster)
        {
            if (fogOfWar == null)
                return false;

            Position from = monster.Position;
            Position to = Player.Position;

            int dx = to.X - from.X;
            int dy = to.Y - from.Y;

            int radius = monster.AggroRadius;

            if (dx * dx + dy * dy > radius * radius)
                return false;

            return fogOfWar.HasLineOfSight(
                from.X, from.Y,
                to.X, to.Y
            );
        }


        private void MoveMonsters()
        {
            if (IsInBattle || IsGameOver)
                return;

            foreach (var entityVM in Entities)
            {
                if (entityVM.Model is not Monster monster)
                    continue;

                if (monster is Boss || !monster.IsAlive)
                    continue;

                if (monster.AggroCooldown > 0)
                {
                    monster.AggroCooldown--;
                    continue;
                }

                bool seesPlayer = CanMonsterSeePlayer(monster);

                if (seesPlayer)
                {
                    if (!monster.IsAggro)
                        soundService.Play("aggro");
                    monster.IsAggro = true;
                    monster.TurnsWithoutSeeingPlayer = 0;
                }
                else if (monster.IsAggro)
                {
                    monster.TurnsWithoutSeeingPlayer++;

                    if (monster.TurnsWithoutSeeingPlayer >= 3)
                    {
                        monster.IsAggro = false;
                        monster.TurnsWithoutSeeingPlayer = 0;
                        monster.ChaseTurns = 0;
                    }
                }

                if (!monster.IsAggro)
                    continue;

                monster.ChaseTurns++;

                if (monster.ChaseTurns % 3 == 0)
                    continue;

                Position? nextStep =
                    monsterMovementService.FindNextStep(
                        Level,
                        monster.Position,
                        Player.Position,
                        (x, y) => GetEntityAt(x, y) != null
                    );

                if (nextStep == null)
                    continue;

                if (nextStep.Equals(Player.Position))
                {
                    StartBattle(monster);
                    return;
                }

                monster.Position = nextStep;
            }
        }

        private void EscapeBattle()
        {
            if (!IsInBattle || CurrentBattle == null ||
                IsBattleActionRunning || IsGameOver)
                return;

            if (!Player.TryUseSmokeBomb())
                return;

            Monster enemy = CurrentBattle.Enemy;

            enemy.IsAggro = false;
            enemy.AggroCooldown = 5;
            enemy.ChaseTurns = 0;
            enemy.TurnsWithoutSeeingPlayer = 0;

            EndBattle();
            UpdateVisibility();
        }
        private async Task RunBattleTurnAsync(
            Func<BattleViewModel, bool> playerAction,
            bool playerDefending = false,
            bool animateAttack = false)
        {
            if (!IsInBattle ||
                CurrentBattle == null ||
                IsBattleActionRunning ||
                IsGameOver)
                return;

            BattleViewModel battle = CurrentBattle;

            IsBattleActionRunning = true;

            try
            {
                // Начинаем анимацию атаки игрока
                if (animateAttack)
                {
                    IsPlayerAttacking = true;
                    await Task.Delay(120);

                    if (!IsInBattle ||
                        !ReferenceEquals(CurrentBattle, battle))
                        return;
                }

                // Выполняем действие игрока
                if (!playerAction(battle))
                    return;

                await Task.Delay(
                    animateAttack ? 330 : BattleDelay
                );

                IsPlayerAttacking = false;

                if (!IsInBattle ||
                    !ReferenceEquals(CurrentBattle, battle))
                    return;

                // Проверяем победу
                if (!battle.Enemy.IsAlive)
                {
                    WinBattle(battle.Enemy);
                    return;
                }

                // Анимация атаки противника
                bool enemyAttacks =
                    battle.CurrentIntent == EnemyIntent.NormalAttack ||
                    battle.CurrentIntent == EnemyIntent.HeavyAttack;

                if (enemyAttacks)
                {
                    IsEnemyAttacking = true;
                    await Task.Delay(120);

                    if (!IsInBattle ||
                        !ReferenceEquals(CurrentBattle, battle))
                        return;
                }

                // Выполняем ход противника
                EnemyTurn(battle, playerDefending);

                if (enemyAttacks)
                    await Task.Delay(240);
            }
            finally
            {
                IsPlayerAttacking = false;
                IsEnemyAttacking = false;
                IsBattleActionRunning = false;
            }
        }
    }
}
