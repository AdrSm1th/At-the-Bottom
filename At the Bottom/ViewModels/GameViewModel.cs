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

        private int goldAtBattleStart;

        private bool isVictoryOpen;
        public bool IsVictoryOpen
        {
            get => isVictoryOpen;
            private set => this.RaiseAndSetIfChanged(ref isVictoryOpen, value);
        }

        private VictoryResult? lastVictory;
        public VictoryResult? LastVictory
        {
            get => lastVictory;
            private set => this.RaiseAndSetIfChanged(ref lastVictory, value);
        }

        public ReactiveCommand<Unit, Unit> AttackCommand { get; }
        public ReactiveCommand<Unit, Unit> DefendCommand { get; }
        public ReactiveCommand<Unit, Unit> UsePotionCommand { get; }
        public ReactiveCommand<Unit, Unit> UpgradeHealthCommand { get; }
        public ReactiveCommand<Unit, Unit> UpgradeDamageCommand { get; }
        public ReactiveCommand<Unit, Unit> UpgradeDefenseCommand { get; }
        public ReactiveCommand<Unit, Unit> BuyPotionCommand { get; }
        public ReactiveCommand<Unit, Unit> BuyPurseCommand { get; }
        public ReactiveCommand<Unit, Unit> BuyTorchCommand { get; }
        public ReactiveCommand<Unit, Unit> LeaveShopCommand { get; }
        public ReactiveCommand<Unit, Unit> ContinueAfterVictoryCommand { get; }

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
                (inBattle, battle) => inBattle && battle != null
            );

            AttackCommand = ReactiveCommand.Create(
                Attack,
                canFight
            );

            DefendCommand = ReactiveCommand.Create(
                Defend,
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

            UsePotionCommand = ReactiveCommand.Create(
                UsePotion,
                canUsePotion
            );

            var canUpgrade = this
                .WhenAnyValue(x => x.IsLevelUpOpen)
                .CombineLatest(
                    Player.WhenAnyValue(p => p.UpgradePoints),
                    (isOpen, points) => isOpen && points > 0
                );

            UpgradeHealthCommand = ReactiveCommand.Create(
                () => ApplyUpgrade(UpgradeType.Health),
                canUpgrade
            );

            UpgradeDamageCommand = ReactiveCommand.Create(
                () => ApplyUpgrade(UpgradeType.Damage),
                canUpgrade
            );

            UpgradeDefenseCommand = ReactiveCommand.Create(
                () => ApplyUpgrade(UpgradeType.Defense),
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

        private void Attack()
        {
            if (CurrentBattle == null)
                return;

            BattleViewModel battle = CurrentBattle;

            int bonusDamage = battle.CounterAttackReady
                ? (Player.Damage + 1) / 2
                : 0;

            // Герой атакует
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

            if (!battle.Enemy.IsAlive)
            {
                WinBattle(battle.Enemy);
                return;
            }

            soundService.Play("attack");

            EnemyTurn(battle);
        }

        private void Defend()
        {
            if (CurrentBattle == null)
            {
                return;
            }

            CurrentBattle.AddLog(
                $"{Player.Name} использует защиту."
            );

            soundService.Play("defend");

            EnemyTurn(CurrentBattle, true);
        }

        private void UsePotion()
        {
            if (!IsInBattle || CurrentBattle == null)
                return;

            int oldHealth = Player.Health;

            if (!Player.TryUsePotion())
                return;

            int healed = Player.Health - oldHealth;

            CurrentBattle.AddLog(
                $"{Player.Name} восстанавливает {healed} HP."
            );

            soundService.Play("potion");

            EnemyTurn(CurrentBattle);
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

                        int damage = battleService.Attack(
                            battle.Enemy,
                            battle.Player,
                            isDefending: playerDefending,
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

            Player.AddRewards(
                enemy.ExperienceReward,
                enemy.GoldReward
            );

            if (enemy is Boss)
            {
                BossDefeated = true;
            }

            LastVictory = new VictoryResult(
                enemy.ExperienceReward,
                enemy.GoldReward,
                stolenGold
            );

            EndBattle();
            IsVictoryOpen = true;
        }


        private void ApplyUpgrade(UpgradeType type)
        {
            if (!Player.TryUpgrade(type))
                return;

            IsLevelUpOpen = Player.UpgradePoints > 0;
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

            IsLevelUpOpen = Player.UpgradePoints > 0;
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

                bool seesPlayer = CanMonsterSeePlayer(monster);

                if (seesPlayer)
                {
                    monster.IsAggro = true;
                    monster.TurnsWithoutSeeingPlayer = 0;
                    soundService.Play("aggro");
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

    }
}
