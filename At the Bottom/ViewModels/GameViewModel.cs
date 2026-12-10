using At_the_Bottom.Models;
using At_the_Bottom.Services;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace At_the_Bottom.ViewModels
{
    public class GameViewModel : ObservableObject
    {
        public Level Level { get; private set; }
        public ObservableCollection<TileViewModel> Tiles { get; }
        public int TileSize { get; } = 32;
        public double CanvasWidth => Level.Width * TileSize;  
        public double CanvasHeight => Level.Height * TileSize;

        public Player Player { get; }
        public ObservableCollection<EntityViewModel> Entities { get; }
        public EntityViewModel PlayerViewModel { get; }

        public int PlayerLevel => Player.Level;
        public int UpgradePoints => Player.UpgradePoints;

        public int PlayerMaxHealth => Player.MaxHealth;
        public int PlayerHealth => Player.Health;
        public int PlayerDamage => Player.Damage;
        public int PlayerDefense => Player.Defense;
        public int PlayerPotions => Player.Potions;

        public int PlayerExperience => Player.Experience;
        public int PlayerExperienceToNextLevel => Player.ExperienceToNextLevel;
        public int PlayerGold => Player.Gold;

        private bool isShopOpen;

        public bool IsShopOpen
        {
            get => isShopOpen;
            private set => SetProperty(ref isShopOpen, value);
        }

        private string shopMessage = "";

        public string ShopMessage
        {
            get => shopMessage;
            private set => SetProperty(ref shopMessage, value);
        }

        private FogOfWar? fogOfWar;
        public int ShopPotionPrice =>
            At_the_Bottom.Models.Player.PotionPrice;

        public int ShopPursePrice =>
            At_the_Bottom.Models.Player.PursePrice;

        public int ShopTorchPrice =>
            At_the_Bottom.Models.Player.TorchPrice;

        public int PlayerPurseCharges =>
            Player.TheftProtectionCharges;

        public bool PlayerTorchActive =>
            Player.TorchActive;

        public bool PlayerTorchForNextFloor =>
            Player.TorchForNextFloor;

        private int goldAtBattleStart;

        private bool isVictoryOpen;
        public bool IsVictoryOpen
        {
            get => isVictoryOpen;
            private set => SetProperty(ref isVictoryOpen, value);
        }

        private VictoryResult? lastVictory;
        public VictoryResult? LastVictory
        {
            get => lastVictory;
            private set => SetProperty(ref lastVictory, value);
        }

        public IRelayCommand AttackCommand { get; }
        public IRelayCommand DefendCommand { get; }
        public IRelayCommand UsePotionCommand { get; }
        public IRelayCommand UpgradeHealthCommand { get; }
        public IRelayCommand UpgradeDamageCommand { get; }
        public IRelayCommand UpgradeDefenseCommand { get; }
        public IRelayCommand BuyPotionCommand { get; }
        public IRelayCommand BuyPurseCommand { get; }
        public IRelayCommand BuyTorchCommand { get; }
        public IRelayCommand LeaveShopCommand { get; }
        public IRelayCommand ContinueAfterVictoryCommand { get; }

        private bool isLevelUpOpen;
        public bool IsLevelUpOpen
        {
            get => isLevelUpOpen;
            private set => SetProperty(ref isLevelUpOpen, value);
        }

        private bool isInBattle = false;
        public bool IsInBattle
        {
            get => isInBattle;
            private set => SetProperty(ref isInBattle, value);
        }


        private BattleViewModel? currentBattle;
        public BattleViewModel? CurrentBattle
        {
            get => currentBattle;
            private set => SetProperty(ref currentBattle, value);
        }

        private bool isGameOver;
        public bool IsGameOver
        {
            get => isGameOver;
            private set => SetProperty(ref isGameOver, value);
        }

        private bool bossDefeated = false;
        public bool BossDefeated
        {
            get => bossDefeated;
            private set => SetProperty(ref bossDefeated, value);
        }

        private int floorNumber = 1;
        public int FloorNumber
        {
            get => floorNumber;
            private set => SetProperty(ref floorNumber, value);
        }

        private readonly BattleService battleService = new();

        public GameViewModel()
        {
            Level = new Level(24, 15);
            Tiles = [];
            Entities = [];
            Player = new Player(new Position(0, 0));
            PlayerViewModel = new EntityViewModel(Player, TileSize);
            LoadFloor(LevelFactory.GenerateRandomFloor(), FloorNumber);

            AttackCommand = new RelayCommand(Attack);
            DefendCommand = new RelayCommand(Defend);
            UsePotionCommand = new RelayCommand(UsePotion);

            UpgradeHealthCommand = new RelayCommand(
                () => ApplyUpgrade(UpgradeType.Health));

            UpgradeDamageCommand = new RelayCommand(
                () => ApplyUpgrade(UpgradeType.Damage));

            UpgradeDefenseCommand = new RelayCommand(
                () => ApplyUpgrade(UpgradeType.Defense));

            BuyPotionCommand = new RelayCommand(
                () => BuyItem(ShopItem.Potion));

            BuyPurseCommand = new RelayCommand(
                () => BuyItem(ShopItem.LockedPurse));

            BuyTorchCommand = new RelayCommand(
                () => BuyItem(ShopItem.Torch));

            LeaveShopCommand = new RelayCommand(LeaveShop);

            ContinueAfterVictoryCommand =
                new RelayCommand(ContinueAfterVictory);
        }

        public bool MovePlayer(int dx, int dy)
        {

            if (IsGameOver || IsLevelUpOpen ||
                IsShopOpen || IsVictoryOpen || IsInBattle)
                return false;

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
            PlayerViewModel.RefreshPosition();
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
            battle.RefreshHealth();

            if (!battle.Enemy.IsAlive)
            {
                WinBattle(battle.Enemy);
                return;
            }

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

            CurrentBattle.RefreshHealth();
            RefreshPlayerStats();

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

            battle.RefreshHealth();
            RefreshPlayerStats();

            if (!battle.Player.IsAlive)
            {
                IsGameOver = true;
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

            RefreshPlayerStats();

            EndBattle();
            IsVictoryOpen = true;
        }


        private void ApplyUpgrade(UpgradeType type)
        {
            if (!Player.TryUpgrade(type))
                return;

            OnPropertyChanged(nameof(UpgradePoints));
            OnPropertyChanged(nameof(PlayerMaxHealth));
            OnPropertyChanged(nameof(PlayerDamage));
            OnPropertyChanged(nameof(PlayerDefense));

            IsLevelUpOpen = Player.UpgradePoints > 0;

            RefreshPlayerStats();
        }

        private void RefreshPlayerStats()
        {
            OnPropertyChanged(nameof(PlayerHealth));
            OnPropertyChanged(nameof(PlayerMaxHealth));
            OnPropertyChanged(nameof(PlayerLevel));

            OnPropertyChanged(nameof(PlayerExperience));
            OnPropertyChanged(nameof(PlayerExperienceToNextLevel));

            OnPropertyChanged(nameof(PlayerGold));
            OnPropertyChanged(nameof(PlayerDamage));
            OnPropertyChanged(nameof(PlayerDefense));
            OnPropertyChanged(nameof(UpgradePoints));
            OnPropertyChanged(nameof(PlayerPotions));

            OnPropertyChanged(nameof(PlayerPurseCharges));
            OnPropertyChanged(nameof(PlayerTorchActive));
            OnPropertyChanged(nameof(PlayerTorchForNextFloor));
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
            PlayerViewModel.RefreshPosition();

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

            RefreshPlayerStats();

            OnPropertyChanged(nameof(Level));
            OnPropertyChanged(nameof(CanvasWidth));
            OnPropertyChanged(nameof(CanvasHeight));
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

            RefreshPlayerStats();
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

            foreach (TileViewModel tileVM in Tiles)
            {
                tileVM.RefreshFog();
            }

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

                RefreshPlayerStats();
                return;
            }

            int stolen = Player.LoseGold(amount);

            if (stolen > 0)
            {
                battle.AddLog(
                    $"Гоблин украл {stolen} золотых!"
                );

            }

            RefreshPlayerStats();
        }

        private void ContinueAfterVictory()
        {
            if (!IsVictoryOpen)
                return;

            IsVictoryOpen = false;

            IsLevelUpOpen = Player.UpgradePoints > 0;
        }
    }
}
