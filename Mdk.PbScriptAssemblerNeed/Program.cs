using Sandbox.Game.EntityComponents;
using Sandbox.ModAPI.Ingame;
using Sandbox.ModAPI.Interfaces;
using SpaceEngineers.Game.ModAPI.Ingame;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using VRage;
using VRage.Collections;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI.Ingame;
using VRage.Game.ModAPI.Ingame.Utilities;
using VRage.Game.ObjectBuilders.Definitions;
using VRageMath;


namespace IngameScript
{
    public partial class Program : MyGridProgram
    {
        /*
         * R e a d m e
         * -----------
         * * Assembler Needs Calculator by Juggernaut93
         * (Modified for custom ore/component support)
         * * HOW TO UPDATE FOR MODS:
         * 1. Go to the 'componentsToIngots' dictionary. Update the 'FP("1")' values with actual crafting costs.
         * 2. Go to the 'conversionRates' dictionary. Update refinery efficiencies for new ores.
         * 3. Go to 'oreToIngot' and 'ingotToOres' to ensure correct mappings if new Ores refine into multiple Ingots.
         */
        //LCDAssemblerMissingIngots

        // This file contains your actual script.
        //
        // You can either keep all your code here, or you can create separate
        // code files to make your program easier to navigate while coding.
        //
        // Go to:
        // https://github.com/malware-dev/MDK-SE/wiki/Quick-Introduction-to-Space-Engineers-Ingame-Scripts
        //
        // to learn more about ingame scripts.

        /***************************************/
/************ CONFIGURATION ************/
/***************************************/
        private const int ASSEMBLER_EFFICIENCY = 1; // 1 for realistic, 3 for 3x, 10 for 10x

        private readonly int
            compWidth = 7,
            ingotWidth = 7,
            oreWidth = 7; // width of shown numerical fields (including dots and suffixes - k, M, G)

        private readonly int ingotDecimals = 2, oreDecimals = 2; // max decimal digits to show

        private readonly bool
            inventoryFromSubgrids = false; // consider inventories on subgrids when computing available materials

        private readonly bool
            refineriesFromSubgrids = false; // consider refineries on subgrids when computing average effectiveness

        private readonly bool
            assemblersFromSubgrids = false; // consider assemblers on subgrids (if no assembler group is specified)

        private readonly bool
            autoResizeText = false; // makes the text fit inside the LCD. If true, it forces the font to be Monospace

        private readonly bool
            fitOn2IfPossible =
                false; // when true, if no valid third LCD is specified, the script will fit ingots and ores on the second LCD

        private readonly bool
            alwaysShowAmmos = false,
            alwaysShowTools =
                false; // show ammos/tools even when no assembler are producing them (beware the screen clutter - Datapads are considered tools)

        private readonly bool
            showAllIngotsOres =
                false; // show all ingots/ores, even if they are not used to build any components shown on the first LCD (scrap will still be ignored if not in inventory)

        private readonly bool
            onlyEnabledAssemblers =
                false; // if true, only enabled assemblers will be considered (if no assembler group is specified)
/**********************************************/
/************ END OF CONFIGURATION ************/
/**********************************************/

/**********************************************/
/************ LOCALIZATION STRINGS ************/
/**********************************************/
        private const string titleGroup = "Assembler group: {0} ({1} assemblers)";
        private const string titleGroupSmallLCD = "{0} ({1} assemblers)";
        private const string titleAuto = "{0} assemblers on grid";
        private const string lcd2Title = "Ingots:          available | needed| missing";
        private const string monospaceFontName = "Monospace";
        private const string effectivenessString = "Effectiveness:";
        private const string thousands = "k", millions = "M", billions = "G";
        private const string noAssembler = "No assemblers found";

// ENUMS FOR MODDED ITEMS
        private enum Ingots
        {
            Cobalt,
            Gold,
            Iron,
            Magnesium,
            Nickel,
            Platinum,
            Silicon,
            Silver,
            Stone,
            Uranium,
            Ice,

            // MODDED INGOTS
            Aluminium,
            Brass,
            Lithium,
            Copper,
            Tin,
            Spice,
            GalenaIngot,
            Unobtany,
            Titanium,
            Lead,
            Prometeus,
            Oil,
            Stromaticite,
            Potassium,
            Nitrogen,
            Carbon,
            DuraniumIngot,
            Coal,
            HyperiumIngot,
            Iridium,
            Chlorine,
            Helium,
            CeramicTile,
            Mercury,
            Osmium,
            Perchlorate,
            Nadium_Crystal,
            Sulfur,
            Trinium,
            Tungsten,
            Vecuronium,
            Zinc,
            KaldarynShard,
            Fulgurius,
            Fluorite,
            Pentaxid,
            Acidium,
            Neutronium,
            Sodium,
            Phosphorus,
            Rhodium,
            FaradiumPellet,
            PrototechScrap,
            Calcium,
            Neodymium,
            Kapireon,
            Refined_Substance_RDelta,
            RTG_Plutonium238
        }

        private readonly Dictionary<string, string> componentTranslation = new Dictionary<string, string>()
        {
            // VANILLA
            ["BulletproofGlass"] = "Bulletproof Glass",
            ["Canvas"] = "Canvas",
            ["ComputerComponent"] = "Computer",
            ["ConstructionComponent"] = "Construction Comp",
            ["DetectorComponent"] = "Detector Comp",
            ["Display"] = "Display",
            ["ExplosivesComponent"] = "Explosives",
            ["GirderComponent"] = "Girder",
            ["GravityGeneratorComponent"] = "Gravity Gen Comp",
            ["InteriorPlate"] = "Interior Plate",
            ["LargeTube"] = "Large Steel Tube",
            ["MedicalComponent"] = "Medical Comp",
            ["MetalGrid"] = "Metal Grid",
            ["MotorComponent"] = "Motor",
            ["PowerCell"] = "Power Cell",
            ["RadioCommunicationComponent"] = "Radio-comm Comp",
            ["ReactorComponent"] = "Reactor Comp",
            ["SmallTube"] = "Small Steel Tube",
            ["SolarCell"] = "Solar Cell",
            ["SteelPlate"] = "Steel Plate",
            ["Superconductor"] = "Superconductor",
            ["ThrustComponent"] = "Thruster Comp",
            ["ZoneChip"] = "Zone Chip",
            ["Datapad"] = "Datapad",

            // MODDED COMPONENTS & ITEMS
            ["SmallCopperTube"] = "Small Copper Tube",
            ["StrongCopperPlate"] = "Strong Copper Plate",
            ["RadiationKit"] = "Radiation Kit",
            ["CoreVoting"] = "Core Voting",
            ["Medkit"] = "Medkit",
            ["Powerkit"] = "Powerkit",
            ["Diode"] = "Diode",
            ["Trinium"] = "Trinium Plate",
            ["CeramicPlate"] = "Ceramic Plate",
            ["BrazingRod"] = "Brazing Rod",
            ["SpaceCredit"] = "Space Credit",
            ["PrototechCoolingUnit"] = "Prototech Cooling",
            ["PrototechMachinery"] = "Prototech Machinery",
            ["AdvancedMotor"] = "Advanced Motor",
            ["LiFePo4Cell"] = "LiFePo4 Cell",
            ["CoreProduction"] = "Core Production",
            ["AlienTechnology"] = "Alien Tech",
            ["Sensor"] = "Sensor",
            ["Stroma_Sleeve"] = "Stroma Sleeve",
            ["Resistor"] = "Resistor",
            ["SteelPulley"] = "Steel Pulley",
            ["Rubber"] = "Rubber",
            ["SteelWire"] = "Steel Wire",
            ["EnergyCristal"] = "Energy Crystal",
            ["GoldWire"] = "Gold Wire",
            ["LED"] = "LED",
            ["LithiumPowerCell"] = "Lithium Power Cell",
            ["Transistor"] = "Transistor",
            ["SteelSpring"] = "Steel Spring",
            ["largehydrogeninjector"] = "Lg H2 Injector",
            ["Plastic"] = "Plastic",
            ["SteelBolt"] = "Steel Bolt",
            ["Reinforced_Mesh"] = "Reinforced Mesh",
            ["CoolingHeatsink"] = "Cooling Heatsink",
            ["PolyCarbonatePlate"] = "PolyCarbonate",
            ["LiSCell"] = "LiS Cell",
            ["BareBrassWire"] = "Bare Brass Wire",
            ["CopperZincPlate"] = "CopperZinc Plate",
            ["DenseSteelPlate"] = "Dense Steel Plate",
            ["FaradiumRing"] = "Faradium Ring",
            ["Flashpowder"] = "Flashpowder",
            ["TitaniumAlloyPlate"] = "Titanium Plate",
            ["PrototechFrame"] = "Prototech Frame",
            ["WeaponKit2"] = "Weapon Kit T2",
            ["PrototechPropulsionUnit"] = "Prototech Propulsion",
            ["PrototechCircuitry"] = "Prototech Circuitry",
            ["PrototechCapacitor"] = "Prototech Capacitor",
            ["KC_Component"] = "KC Component",
            ["ReinforcedPlate"] = "Reinforced Plate",
            ["LeadPlate"] = "Lead Plate",
            ["Circuit"] = "Circuit",
            ["CapacitorBank"] = "Capacitor Bank",
            ["HeatSink-T2"] = "HeatSink T2",
            ["AluminiumPlate"] = "Aluminium Plate",
            ["LeadAcidCell"] = "Lead Acid Cell",
            ["TradersLicense"] = "Trader's License",
            ["CoreWeapons"] = "Core Weapons",
            ["CopperWire"] = "Copper Wire",
            ["PVPLicense"] = "PVP License",
            ["ShieldFrequencyModule"] = "Shield Freq Mod",
            ["MediumCopperTube"] = "Med Copper Tube",
            ["DuraniumPlate"] = "Duranium Plate",
            ["ResearchCorePowerCell"] = "Research Core Cell",
            ["Neutronium"] = "Neutronium Comp",
            ["PrototechPanel"] = "Prototech Panel",

            // AMMOS
            ["NATO_25x184mmMagazine"] = "Gatling Ammo",
            ["Missile200mm"] = "Missile",
            ["SemiAutoPistolMagazine"] = "S-10 Mag",
            ["FullAutoPistolMagazine"] = "S-20A Mag",
            ["ElitePistolMagazine"] = "S-10E Mag",
            ["AutomaticRifleGun_Mag_20rd"] = "MR-20 Mag",
            ["RapidFireAutomaticRifleGun_Mag_50rd"] = "MR-50A Mag",
            ["PreciseAutomaticRifleGun_Mag_5rd"] = "MR-8P Mag",
            ["UltimateAutomaticRifleGun_Mag_30rd"] = "MR-30E Mag",
            ["AutocannonClip"] = "Autocannon Mag",
            ["LargeCalibreAmmo"] = "Artillery Shell",
            ["MediumCalibreAmmo"] = "Assault Shell",
            ["LargeRailgunAmmo"] = "Lg Railgun Sabot",
            ["SmallRailgunAmmo"] = "Sm Railgun Sabot",
            ["FlareClip"] = "Flare Clip",

            // TOOLS & WEAPONS
            ["OxygenBottle"] = "Oxygen Bottle",
            ["HydrogenBottle"] = "Hydrogen Bottle",
            ["AutomaticRifle"] = "MR-20 Rifle",
            ["RapidFireAutomaticRifle"] = "MR-50A Rifle",
            ["PreciseAutomaticRifle"] = "MR-8P Rifle",
            ["UltimateAutomaticRifle"] = "MR-30E Rifle",
            ["Welder"] = "Welder 1",
            ["Welder2"] = "Welder 2",
            ["Welder3"] = "Welder 3",
            ["Welder4"] = "Welder 4",
            ["AngleGrinder"] = "Grinder 1",
            ["AngleGrinder2"] = "Grinder 2",
            ["AngleGrinder3"] = "Grinder 3",
            ["AngleGrinder4"] = "Grinder 4",
            ["HandDrill"] = "Drill 1",
            ["HandDrill2"] = "Drill 2",
            ["HandDrill3"] = "Drill 3",
            ["HandDrill4"] = "Drill 4",
            ["BasicHandHeldLauncher"] = "RO-1 Launcher",
            ["AdvancedHandHeldLauncher"] = "PRO-1 Launcher",
            ["SemiAutoPistol"] = "S-10 Pistol",
            ["FullAutoPistol"] = "S-20A Pistol",
            ["EliteAutoPistol"] = "S-10E Pistol",
            ["FlareGun"] = "Flare Gun",
        };

        private readonly Dictionary<Ingots, string> ingotTranslation = new Dictionary<Ingots, string>()
        {
            [Ingots.Cobalt] = "Cobalt Ingot",
            [Ingots.Gold] = "Gold Ingot",
            [Ingots.Iron] = "Iron Ingot",
            [Ingots.Magnesium] = "Magnesium Powder",
            [Ingots.Nickel] = "Nickel Ingot",
            [Ingots.Platinum] = "Platinum Ingot",
            [Ingots.Silicon] = "Silicon Wafer",
            [Ingots.Silver] = "Silver Ingot",
            [Ingots.Stone] = "Gravel",
            [Ingots.Uranium] = "Uranium Ingot",
            // MODDED
            [Ingots.Aluminium] = "Aluminium Ingot",
            [Ingots.Brass] = "Brass Ingot",
            [Ingots.Lithium] = "Lithium Ingot",
            [Ingots.Copper] = "Copper Ingot",
            [Ingots.Tin] = "Tin Ingot",
            [Ingots.Spice] = "Spice",
            [Ingots.GalenaIngot] = "Galena Ingot",
            [Ingots.Unobtany] = "Unobtany Ingot",
            [Ingots.Titanium] = "Titanium Ingot",
            [Ingots.Lead] = "Lead Ingot",
            [Ingots.Prometeus] = "Prometeus Ingot",
            [Ingots.Oil] = "Oil",
            [Ingots.Stromaticite] = "Stromaticite",
            [Ingots.Potassium] = "Potassium",
            [Ingots.Nitrogen] = "Nitrogen",
            [Ingots.Carbon] = "Carbon",
            [Ingots.DuraniumIngot] = "Duranium Ingot",
            [Ingots.Coal] = "Coal",
            [Ingots.HyperiumIngot] = "Hyperium Ingot",
            [Ingots.Iridium] = "Iridium Ingot",
            [Ingots.Chlorine] = "Chlorine",
            [Ingots.Helium] = "Helium",
            [Ingots.CeramicTile] = "Ceramic Tile",
            [Ingots.Mercury] = "Mercury",
            [Ingots.Osmium] = "Osmium Ingot",
            [Ingots.Perchlorate] = "Perchlorate",
            [Ingots.Nadium_Crystal] = "Nadium Crystal",
            [Ingots.Sulfur] = "Sulfur",
            [Ingots.Trinium] = "Trinium Ingot",
            [Ingots.Tungsten] = "Tungsten Ingot",
            [Ingots.Vecuronium] = "Vecuronium Ingot",
            [Ingots.Zinc] = "Zinc Ingot",
            [Ingots.KaldarynShard] = "Kaldaryn Shard",
            [Ingots.Fulgurius] = "Fulgurius Ingot",
            [Ingots.Fluorite] = "Fluorite",
            [Ingots.Pentaxid] = "Pentaxid",
            [Ingots.Acidium] = "Acidium",
            [Ingots.Neutronium] = "Neutronium Ingot",
            [Ingots.Sodium] = "Sodium",
            [Ingots.Phosphorus] = "Phosphorus",
            [Ingots.Rhodium] = "Rhodium Ingot",
            [Ingots.FaradiumPellet] = "Faradium Pellet",
            [Ingots.PrototechScrap] = "Prototech Scrap",
            [Ingots.Ice] = "Ice",
            [Ingots.Calcium] = "Calcium Ingot",
        };
/*****************************************************/
/************ END OF LOCALIZATION STRINGS ************/
/*****************************************************/

        private static VRage.MyFixedPoint FP(string val)
        {
            return VRage.MyFixedPoint.DeserializeString(val);
        }

        private readonly Dictionary<string, Dictionary<Ingots, VRage.MyFixedPoint>> componentsToIngots =
            new Dictionary<string, Dictionary<Ingots, VRage.MyFixedPoint>>()
            {
                // VANILLA
                ["BulletproofGlass"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Silicon] = 15 },
                ["Canvas"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Iron] = 2, [Ingots.Silicon] = 35 },
                ["ComputerComponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = FP("0.5"), [Ingots.Silicon] = FP("0.2") },
                ["ConstructionComponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Iron] = 8 },
                ["DetectorComponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 5, [Ingots.Nickel] = 15 },
                ["Display"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Iron] = 1, [Ingots.Silicon] = 5 },
                ["ExplosivesComponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Silicon] = FP("0.5"), [Ingots.Magnesium] = 2 },
                ["GirderComponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Iron] = 6 },
                ["GravityGeneratorComponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 600, [Ingots.Silver] = 5, [Ingots.Gold] = 10, [Ingots.Cobalt] = 220 },
                ["InteriorPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Iron] = 3 },
                ["LargeTube"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Iron] = 30 },
                ["MedicalComponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 60, [Ingots.Nickel] = 70, [Ingots.Silver] = 20 },
                ["MetalGrid"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 12, [Ingots.Nickel] = 5, [Ingots.Cobalt] = 3 },
                ["MotorComponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 20, [Ingots.Nickel] = 5 },
                ["PowerCell"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 10, [Ingots.Nickel] = 2, [Ingots.Silicon] = 1 },
                ["RadioCommunicationComponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 8, [Ingots.Silicon] = 1 },
                ["ReactorComponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 15, [Ingots.Stone] = 20, [Ingots.Silver] = 5 },
                ["SmallTube"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Iron] = 5 },
                ["SolarCell"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Nickel] = 3, [Ingots.Silicon] = 6 },
                ["SteelPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Iron] = 21 },
                ["Superconductor"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 10, [Ingots.Gold] = 2 },
                ["ThrustComponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                {
                    [Ingots.Iron] = 30, [Ingots.Cobalt] = 10, [Ingots.Gold] = 1, [Ingots.Platinum] = FP("0.4")
                },
                ["Datapad"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 1, [Ingots.Silicon] = 5, [Ingots.Stone] = 1 },
                ["ZoneChip"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { },

                // MODDED COMPONENTS - TODO: UPDATE INGREDIENTS
                ["AdvancedMotor"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                {
                    [Ingots.Aluminium] = 90, [Ingots.Copper] = 45, [Ingots.Potassium] = 25, [Ingots.Nitrogen] = 35,
                    [Ingots.Iron] = 100, [Ingots.Cobalt] = 90, [Ingots.Silver] = 55
                },
                ["BallBearing"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Tin] = 25, [Ingots.Potassium] = 45, [Ingots.Carbon] = 20, [Ingots.Helium] = 15, [Ingots.Iron] = 65 },
                ["Brass"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lithium] = 9, [Ingots.Copper] = 6, [Ingots.Spice] = 3, [Ingots.Iron] = 30},
                ["CeramicPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>(){ [Ingots.CeramicTile] = 50, [Ingots.Copper] = 120, [Ingots.Stone] = 25, [Ingots.Iron] = 20 },
                ["Chain"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Perchlorate] = 60, [Ingots.Stromaticite] = 90, [Ingots.Nitrogen] = 45, [Ingots.Iron] = 140, [Ingots.Magnesium] = 50 },
                ["CopperWire"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Copper] = 1 }, // TODO
                ["Diode"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Tin] = 20, [Ingots.Brass] = 25, [Ingots.Spice] = 15, [Ingots.Nickel] = 45, [Ingots.Magnesium] = 15 },
                ["EnergyCristal"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Tin] = 100, [Ingots.Perchlorate] = 90, [Ingots.Brass] = 50, [Ingots.Stromaticite] = 55, [Ingots.Chlorine] = 20, [Ingots.Nickel] = 150, [Ingots.Silicon] = 25, [Ingots.Platinum] = 140 },
                ["GoldWire"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Gold] = 100, [Ingots.Oil] = 115, [Ingots.Stromaticite] = 50, [Ingots.Calcium] = 35, [Ingots.Chlorine] = 30 },
                ["largehydrogeninjector"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lithium] = 40, [Ingots.Aluminium] = 44, [Ingots.Tin] = 50, [Ingots.Copper] = 33, [Ingots.Brass] = 20, [Ingots.Spice] = 50, [Ingots.Stromaticite] = 40, [Ingots.Nitrogen] = 35, [Ingots.Iron] = 50, [Ingots.Nickel] = 90, [Ingots.Uranium] = 30 },
                ["LED"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Aluminium] = 40, [Ingots.Brass] = 50, [Ingots.Helium] = 25, [Ingots.Cobalt] = 45, [Ingots.Magnesium] = 30 },
                ["LiFePo4Cell"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Lithium] = 90, [Ingots.Aluminium] = 65, [Ingots.Brass] = 45,  [Ingots.Calcium] = 40,  [Ingots.Nitrogen] = 70, [Ingots.Iron] = 100, [Ingots.Cobalt] = 90}, //Lithium-ion battery
                ["LithiumPowerCell"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Lithium] = 50, [Ingots.Aluminium] = 150, [Ingots.Tin] = 90, [Ingots.Copper] = 120, [Ingots.Brass] = 50, [Ingots.Chlorine] = 40, [Ingots.Nickel] = 100, [Ingots.Silver] = 120 },
                ["Plastic"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Perchlorate] = 90, [Ingots.Oil] = 20, [Ingots.Stromaticite] = 110, [Ingots.Chlorine] = 120 },
                ["Resistor"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Aluminium] = 25, [Ingots.Copper] = 35, [Ingots.Oil] = 70, [Ingots.Brass] = 40, [Ingots.Gold] = 55, [Ingots.Platinum] = 45 },
                ["Rubber"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Coal] = 20, [Ingots.Perchlorate] = 18, [Ingots.Oil] = 25, [Ingots.Stromaticite] = 11, [Ingots.Calcium] = 15, [Ingots.Chlorine] = 13 },
                ["Sensor"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Tin] = 15, [Ingots.Copper] = 20, [Ingots.Brass] = 45, [Ingots.Nickel] = 20, [Ingots.Silver] = 30, [Ingots.Platinum] = 10 },
                ["SmallCopperTube"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Copper] = 90, [Ingots.Aluminium] = 40, [Ingots.Iron] = 50, [Ingots.Nickel] = 45, [Ingots.Cobalt] = 25 },
                ["SteelBolt"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Perchlorate] = 20, [Ingots.CeramicTile] = 15, [Ingots.Stone] = 60, [Ingots.Iron] = 45 },
                ["SteelPulley"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Nickel] = 15, [Ingots.Cobalt] = 45, [Ingots.Iron] = 55 },
                ["SteelSpring"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Coal] = 35, [Ingots.Perchlorate] = 25, [Ingots.Carbon] = 15, [Ingots.Iron] = 45, [Ingots.Cobalt] = 40, [Ingots.Silicon] = 40 },
                ["SteelWire"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Oil] = 115, [Ingots.Stromaticite] = 50, [Ingots.Calcium] = 35, [Ingots.Chlorine] = 30, [Ingots.Iron] = 90 },
                ["Stroma_Sleeve"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Aluminium] = 110, [Ingots.Perchlorate] = 25, [Ingots.Spice] = 20, [Ingots.Stromaticite] = 45, [Ingots.Iron] = 100, [Ingots.Silicon] = 50, [Ingots.Platinum] = 55 },
                ["StrongCopperPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Copper] = 35, [Ingots.Aluminium] = 25, [Ingots.Cobalt] = 30, [Ingots.Silicon] = 45, [Ingots.Nickel] = 35 },
                ["Transistor"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Tin] = 25, [Ingots.Copper] = 30, [Ingots.Brass] = 20, [Ingots.Spice] = 10, [Ingots.Chlorine] = 5, [Ingots.Nickel] = 55 },
                //Tier 2
                ["AdvancedThrustModule"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 35,[Ingots.Sulfur] = 90,[Ingots.Titanium] = 35,[Ingots.Mercury] = 50,[Ingots.Copper] = 75,[Ingots.Chlorine] = 35,[Ingots.Iron] = 150,[Ingots.Cobalt] = 45,[Ingots.Platinum] = 50 },
                ["AluminiumFanBlade"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 45,[Ingots.Aluminium] = 90,[Ingots.Zinc] = 50,[Ingots.Tungsten] = 45 },
                ["AluminiumPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 45,[Ingots.Aluminium] = 100,[Ingots.DuraniumIngot] = 90,[Ingots.Iron] = 50 },
                ["CapacitorBank"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Aluminium] = 55,[Ingots.Zinc] = 150,[Ingots.Titanium] = 140,[Ingots.Pentaxid] = 55,[Ingots.Sodium] = 50,[Ingots.Phosphorus] = 30,[Ingots.Nickel] = 100,[Ingots.Silicon] = 70,[Ingots.Gold] = 80 },
                ["Circuit"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lithium] = 45,[Ingots.Sulfur] = 50,[Ingots.Mercury] = 55,[Ingots.Tungsten] = 25,[Ingots.Pentaxid] = 100,[Ingots.Stromaticite] = 90,[Ingots.Helium] = 50,[Ingots.Nickel] = 100,[Ingots.Cobalt] = 115 }, // improved Scheme
                ["CompositePlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Zinc] = 90,[Ingots.Titanium] = 120, [Ingots.Brass] = 50, [Ingots.DuraniumIngot] = 65, [Ingots.Nitrogen] = 45, [Ingots.Iron] = 100, [Ingots.Cobalt] = 90, [Ingots.Silicon] = 45, [Ingots.Gold] = 60 },
                ["CoolingHeatsink"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 100, [Ingots.Aluminium] = 150, [Ingots.Sulfur] = 55, [Ingots.Zinc] = 75, [Ingots.Brass] = 75, [Ingots.Carbon] = 120, [Ingots.Chlorine] = 25, [Ingots.Helium] = 25, [Ingots.Sodium] = 40, [Ingots.Phosphorus] = 65, [Ingots.Silver] = 80, [Ingots.Platinum] = 15 },
                ["CopperPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Sulfur] = 20, [Ingots.Tungsten] = 45, [Ingots.Copper] = 120, [Ingots.Brass] = 90, [Ingots.Iron] = 35, [Ingots.Cobalt] = 50 },
                ["Cutters"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 45, [Ingots.Mercury] = 60, [Ingots.Tungsten] = 120, [Ingots.Stromaticite] = 20, [Ingots.Phosphorus] = 30, [Ingots.Iron] = 150, [Ingots.Nickel] = 45, [Ingots.Cobalt] = 25 },
                ["DenseSteelPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Zinc] = 150, [Ingots.Titanium] = 50, [Ingots.Tin] = 115, [Ingots.Spice] = 100, [Ingots.Potassium] = 90, [Ingots.Sodium] = 120, [Ingots.Iron] = 50 },
                ["DuraniumPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Aluminium] = 55, [Ingots.Copper] = 45, [Ingots.DuraniumIngot] = 90, [Ingots.Iron] = 100, [Ingots.Cobalt] = 30 },
                ["Heatsink"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Aluminium] = 100, [Ingots.Zinc] = 45, [Ingots.Tungsten] = 90, [Ingots.Perchlorate] = 30, [Ingots.DuraniumIngot] = 35, [Ingots.Nickel] = 90, [Ingots.Cobalt] = 115, [Ingots.Silicon] = 135 },
                ["HeatSink-T2"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 90, [Ingots.Aluminium] = 45, [Ingots.Zinc] = 115, [Ingots.Mercury] = 30, [Ingots.Tungsten] = 25, [Ingots.Perchlorate] = 35, [Ingots.DuraniumIngot] = 100, [Ingots.Nitrogen] = 55, [Ingots.Nickel] = 90, [Ingots.Silicon] = 105 },
                ["LeadAcidCell"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 100, [Ingots.Aluminium] = 35, [Ingots.Sulfur] = 90, [Ingots.Perchlorate] = 140, [Ingots.Oil] = 25, [Ingots.Nitrogen] = 75, [Ingots.Iron] = 60, [Ingots.Nickel] = 45 },
                ["LeadPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 90, [Ingots.Aluminium] = 45, [Ingots.Sulfur] = 50, [Ingots.Tin] = 25, [Ingots.Nitrogen] = 40, [Ingots.Iron] = 100 },
                ["LiSCell"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 45, [Ingots.Sulfur] = 100, [Ingots.Zinc] = 55, [Ingots.Mercury] = 25, [Ingots.Perchlorate] = 35, [Ingots.Oil] = 100, [Ingots.Chlorine] = 70, [Ingots.Magnesium] = 120 }, // Lithium-sulfur battery
                ["MediumCopperTube"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Aluminium] = 40, [Ingots.Mercury] = 50, [Ingots.Tungsten] = 45, [Ingots.Copper] = 150, [Ingots.Iron] = 20, [Ingots.Nickel] = 45, [Ingots.Cobalt] = 40 },
                ["PolyCarbonatePlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 45, [Ingots.Zinc] = 25, [Ingots.Carbon] = 150, [Ingots.Helium] = 45, [Ingots.Iron] = 50, [Ingots.Magnesium] = 90 },
                ["Reinforced_Mesh"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lithium] = 50, [Ingots.Zinc] = 90, [Ingots.Titanium] = 150, [Ingots.Copper] = 90, [Ingots.Stromaticite] = 50, [Ingots.Calcium] = 120, [Ingots.Iron] = 45 },
                ["ReinforcedPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 100, [Ingots.Aluminium] = 120, [Ingots.Titanium] = 150, [Ingots.Copper] = 55, [Ingots.Carbon] = 45, [Ingots.Iron] = 50 },
                ["ShieldFrequencyModule"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Zinc] = 90, [Ingots.Titanium] = 35, [Ingots.Tungsten] = 70, [Ingots.Pentaxid] = 95, [Ingots.KaldarynShard] = 100, [Ingots.Potassium] = 50, [Ingots.Sodium] = 30 },
                ["TitaniumPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Titanium] = 150, [Ingots.Tin] = 90, [Ingots.Copper] = 120, [Ingots.Iron] = 25, [Ingots.Silicon] = 110 },
                ["TitaniumTube"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Titanium] = 90, [Ingots.Tin] = 70, [Ingots.Copper] = 50, [Ingots.Carbon] = 25, [Ingots.Iron] = 120 },
                //Tier 3
                ["AdvancedReactorBundle"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Zinc] = 150, [Ingots.Mercury] = 90, [Ingots.Tungsten] = 75, [Ingots.Osmium] = 120, [Ingots.HyperiumIngot] = 50, [Ingots.DuraniumIngot] = 80, [Ingots.Rhodium] = 52, [Ingots.Nadium_Crystal] = 100, [Ingots.Silver] = 83, [Ingots.Gold] = 25},
                ["ArcReactorcomponent"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Aluminium] = 50, [Ingots.Sulfur] = 35, [Ingots.Tin] = 150, [Ingots.Brass] = 120, [Ingots.Nitrogen] = 55, [Ingots.Trinium] = 75, [Ingots.Neodymium] = 50, [Ingots.Nadium_Crystal] = 140, [Ingots.Cobalt] = 45, [Ingots.Silver] = 55},
                ["BareBrassWire"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 45, [Ingots.Sulfur] = 20, [Ingots.Iridium] = 25, [Ingots.Brass] = 60, [Ingots.Rhodium] = 30, [Ingots.Carbon] = 15, [Ingots.Iron] = 30, [Ingots.Gold] = 35},
                ["BrazingRod"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Titanium] = 90, [Ingots.Osmium] = 60, [Ingots.Oil] = 15, [Ingots.HyperiumIngot] = 20, [Ingots.Helium] = 25, [Ingots.Phosphorus] = 4, [Ingots.Iron] = 25, [Ingots.Silver] = 30},
                ["CopperZincPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Zinc] = 25, [Ingots.Osmium] = 60, [Ingots.Copper] = 20, [Ingots.Brass] = 90, [Ingots.HyperiumIngot] = 120, [Ingots.Neutronium] = 20, [Ingots.Iron] = 50},
                ["dcZincPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Aluminium] = 120, [Ingots.Zinc] = 25, [Ingots.Tungsten] = 20, [Ingots.HyperiumIngot] = 50, [Ingots.Rhodium] = 90, [Ingots.Iron] = 50},
                ["DiamondTooling"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Sulfur] = 45, [Ingots.Osmium] = 90, [Ingots.Tin] = 75, [Ingots.Brass] = 62, [Ingots.Rhodium] = 120, [Ingots.Neutronium] = 40, [Ingots.Iron] = 50, [Ingots.Gold] = 20, [Ingots.Carbon] = 30, [Ingots.Nitrogen] = 20},
                ["FaradiumRing"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Iridium] = 100, [Ingots.FaradiumPellet] = 140, [Ingots.Iron] = 75, [Ingots.Magnesium] = 100, [Ingots.Platinum] = 50},
                ["Filter"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Coal] = 100, [Ingots.Osmium] = 45, [Ingots.Pentaxid] = 60, [Ingots.Spice] = 15, [Ingots.Stone] = 45},
                ["Flashpowder"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Sulfur] = 90, [Ingots.HyperiumIngot] = 120, [Ingots.Sodium] = 110, [Ingots.Nadium_Crystal] = 20, [Ingots.Magnesium] = 150, [Ingots.Gold] = 100},
                ["FocusPrysm"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lithium] = 90, [Ingots.Sulfur] = 60, [Ingots.Potassium] = 75, [Ingots.FaradiumPellet] = 30, [Ingots.Trinium] = 150, [Ingots.Neutronium] = 120, [Ingots.Nadium_Crystal] = 90, [Ingots.Magnesium] = 25},
                ["KC_Component"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Osmium] = 150, [Ingots.Iridium] = 120, [Ingots.Perchlorate] = 90, [Ingots.DuraniumIngot] = 40, [Ingots.KaldarynShard] = 50, [Ingots.Sodium] = 55, [Ingots.Iron] = 50, [Ingots.Platinum] = 24},
                ["LargeCopperTube"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Aluminium] = 45, [Ingots.Tungsten] = 75, [Ingots.Copper] = 150, [Ingots.FaradiumPellet] = 20, [Ingots.Neutronium] = 50, [Ingots.Iron] = 90, [Ingots.Nickel] = 100, [Ingots.Cobalt] = 115},
                ["LiIonCell"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lithium] = 100, [Ingots.Sulfur] = 90, [Ingots.Osmium] = 150, [Ingots.Iridium] = 120, [Ingots.Brass] = 24, [Ingots.HyperiumIngot] = 45, [Ingots.Platinum] = 65},
                ["Optic"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Sulfur] = 90, [Ingots.Iridium] = 100, [Ingots.HyperiumIngot] = 120, [Ingots.FaradiumPellet] = 55, [Ingots.Nadium_Crystal] = 115, [Ingots.Phosphorus] = 135},
                ["PowerCoupler"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Zinc] = 45, [Ingots.Mercury] = 120, [Ingots.Rhodium] = 95, [Ingots.Trinium] = 90, [Ingots.Phosphorus] = 100, [Ingots.Platinum] = 150},
                ["PowerRegulator"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Osmium] = 120, [Ingots.Perchlorate] = 90, [Ingots.Oil] = 50, [Ingots.Rhodium] = 55, [Ingots.Trinium] = 100, [Ingots.Neutronium] = 70, [Ingots.Gold] = 70},
                ["TitaniumAlloyPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Titanium] = 150, [Ingots.Coal] = 45, [Ingots.Iridium] = 30, [Ingots.Calcium] = 20, [Ingots.Rhodium] = 25, [Ingots.Iron] = 100, [Ingots.Silicon] = 90},
                ["Trinium"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Lead] = 50, [Ingots.Titanium] = 90, [Ingots.Brass] = 45, [Ingots.Rhodium] = 120, [Ingots.Trinium] = 150, [Ingots.Nickel] = 40, [Ingots.Gold] = 25},
                ["TungstenAlloyPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Tungsten] = 50, [Ingots.Osmium] = 45, [Ingots.Iridium] = 94, [Ingots.Brass] = 120, [Ingots.Iron] = 25, [Ingots.Nickel] = 45, [Ingots.Cobalt] = 50},
                ["WarpCell"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Zinc] = 140, [Ingots.Iridium] = 90, [Ingots.Oil] = 45, [Ingots.Rhodium] = 100, [Ingots.Helium] = 45, [Ingots.Neodymium] = 60, [Ingots.Cobalt] = 50},
                //Tier 4
                ["CPU"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Fluorite] = 120, [Ingots.Acidium] = 90, [Ingots.FaradiumPellet] = 95, [Ingots.Silicon] = 100, [Ingots.Gold] = 30, [Ingots.Platinum] = 40},
                ["CryoPump"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Sulfur] = 45, [Ingots.Fluorite] = 90, [Ingots.Acidium] = 120, [Ingots.Fulgurius] = 50, [Ingots.Unobtany] = 75, [Ingots.Rhodium] = 35, [Ingots.Nadium_Crystal] = 50},
                ["Datachip"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Acidium] = 100, [Ingots.Kapireon] = 130, [Ingots.GalenaIngot] = 150},
                ["Neutronium"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Titanium] = 45, [Ingots.Acidium] = 100, [Ingots.Fulgurius] = 90, [Ingots.Vecuronium] = 50, [Ingots.Neutronium] = 40, [Ingots.Platinum] = 150, [Ingots.Uranium] = 70},
                ["Octocore"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Fulgurius] = 90, [Ingots.Kapireon] = 50, [Ingots.Vecuronium] = 100, [Ingots.Trinium] = 90, [Ingots.Nadium_Crystal] = 40, [Ingots.Magnesium] = 55},
                ["Plasmaturbine"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Titanium] = 45, [Ingots.Acidium] = 100, [Ingots.Fulgurius] = 90, [Ingots.Vecuronium] = 50, [Ingots.Neutronium] = 40, [Ingots.Platinum] = 150, [Ingots.Uranium] = 70},
                ["PWMCircuit"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Osmium] = 80, [Ingots.Unobtany] = 50, [Ingots.GalenaIngot] = 105, [Ingots.FaradiumPellet] = 70, [Ingots.Cobalt] = 30, [Ingots.Silicon] = 37},
                ["RDeltaGravitationalManipulator"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Osmium] = 20, [Ingots.Kapireon] = 40, [Ingots.Unobtany] = 50, [Ingots.Refined_Substance_RDelta] = 40, [Ingots.Rhodium] = 100, [Ingots.Trinium] = 45, [Ingots.Nadium_Crystal] = 25},
                ["SafetyBypass"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Fluorite] = 80, [Ingots.Fulgurius] = 95, [Ingots.Refined_Substance_RDelta] = 100, [Ingots.Neutronium] = 100, [Ingots.Silver] = 30, [Ingots.Platinum] = 24},
                ["StrongTitanPlate"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Titanium] = 50, [Ingots.Fluorite] = 30, [Ingots.Acidium] = 20, [Ingots.Osmium] = 120, [Ingots.GalenaIngot] = 60, [Ingots.DuraniumIngot] = 90, [Ingots.Chlorine] = 50, [Ingots.Neodymium] = 90},
                ["Xenucore"] = new Dictionary<Ingots, VRage.MyFixedPoint>() {[Ingots.Osmium] = 100, [Ingots.Fulgurius] = 60, [Ingots.Vecuronium] = 75, [Ingots.HyperiumIngot] = 90, [Ingots.Trinium] = 20, [Ingots.Iron] = 150, [Ingots.Magnesium] = 75, [Ingots.Uranium] = 20},

                ["Nitrogen"] = new Dictionary<Ingots, VRage.MyFixedPoint>() {[Ingots.Ice] = 20, [Ingots.Iron] = 20, [Ingots.Stone] = 20},
                ["Chlorine"] = new Dictionary<Ingots, VRage.MyFixedPoint>() {[Ingots.Ice] = 20, [Ingots.Iron] = 30, [Ingots.Perchlorate] = 20},
                ["Helium"] = new Dictionary<Ingots, VRage.MyFixedPoint>() {[Ingots.Ice] = 30, [Ingots.Iron] = 25, [Ingots.Magnesium] = 20},

                // VANILLA AMMO
                ["NATO_25x184mmMagazine"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 40, [Ingots.Nickel] = 5, [Ingots.Magnesium] = 3 },
                ["SemiAutoPistolMagazine"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = FP("0.25"), [Ingots.Nickel] = FP("0.05"), [Ingots.Magnesium] = FP("0.05") },
                ["FullAutoPistolMagazine"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = FP("0.5"), [Ingots.Nickel] = FP("0.1"), [Ingots.Magnesium] = FP("0.1") },
                ["ElitePistolMagazine"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = FP("0.3"), [Ingots.Nickel] = FP("0.1"), [Ingots.Magnesium] = FP("0.1") },
                ["AutomaticRifleGun_Mag_20rd"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = FP("0.8"), [Ingots.Nickel] = FP("0.2"), [Ingots.Magnesium] = FP("0.15") },
                ["RapidFireAutomaticRifleGun_Mag_50rd"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 2, [Ingots.Nickel] = FP("0.5"), [Ingots.Magnesium] = FP("0.4") },
                ["PreciseAutomaticRifleGun_Mag_5rd"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = FP("0.8"), [Ingots.Nickel] = FP("0.2"), [Ingots.Magnesium] = FP("0.15") },
                ["UltimateAutomaticRifleGun_Mag_30rd"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = FP("1.2"), [Ingots.Nickel] = FP("0.4"), [Ingots.Magnesium] = FP("0.25") },
                ["Missile200mm"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                {
                    [Ingots.Iron] = 55, [Ingots.Nickel] = 7, [Ingots.Magnesium] = FP("1.2"),
                    [Ingots.Silicon] = FP("0.2"), [Ingots.Uranium] = FP("0.1"), [Ingots.Platinum] = FP("0.04")
                },
                ["AutocannonClip"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 25, [Ingots.Nickel] = 3, [Ingots.Magnesium] = 2 },
                ["LargeCalibreAmmo"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                {
                    [Ingots.Iron] = 60, [Ingots.Nickel] = 8, [Ingots.Magnesium] = 5, [Ingots.Uranium] = FP("0.1")
                },
                ["MediumCalibreAmmo"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 15, [Ingots.Nickel] = 2, [Ingots.Magnesium] = FP("1.2") },
                ["LargeRailgunAmmo"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 20, [Ingots.Nickel] = 3, [Ingots.Silicon] = 30, [Ingots.Uranium] = 1 },
                ["SmallRailgunAmmo"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                {
                    [Ingots.Iron] = 4, [Ingots.Nickel] = FP("0.5"), [Ingots.Silicon] = 5, [Ingots.Uranium] = FP("0.2")
                },
                // MODDED AMMO - TODO
                ["FlareClip"] = new Dictionary<Ingots, VRage.MyFixedPoint>() { [Ingots.Magnesium] = 1 }, // TODO

                // VANILLA TOOLS
                ["OxygenBottle"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 80, [Ingots.Nickel] = 30, [Ingots.Silicon] = 10 },
                ["HydrogenBottle"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 80, [Ingots.Nickel] = 30, [Ingots.Silicon] = 10 },
                ["AutomaticRifle"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 3, [Ingots.Nickel] = 1 },
                ["RapidFireAutomaticRifle"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 3, [Ingots.Nickel] = 8 },
                ["PreciseAutomaticRifle"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 3, [Ingots.Nickel] = 1, [Ingots.Cobalt] = 5 },
                ["UltimateAutomaticRifle"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 3, [Ingots.Nickel] = 1, [Ingots.Platinum] = 4, [Ingots.Silver] = 6 },
                ["Welder"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 5, [Ingots.Nickel] = 1, [Ingots.Stone] = 3 },
                ["Welder2"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                {
                    [Ingots.Iron] = 5, [Ingots.Nickel] = 1, [Ingots.Cobalt] = FP("0.2"), [Ingots.Silicon] = 2
                },
                ["Welder3"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                {
                    [Ingots.Iron] = 5, [Ingots.Nickel] = 1, [Ingots.Cobalt] = FP("0.2"), [Ingots.Silver] = 2
                },
                ["Welder4"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                {
                    [Ingots.Iron] = 5, [Ingots.Nickel] = 1, [Ingots.Cobalt] = FP("0.2"), [Ingots.Platinum] = 2
                },
                ["AngleGrinder"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 3, [Ingots.Nickel] = 1, [Ingots.Stone] = 5, [Ingots.Silicon] = 1 },
                ["AngleGrinder2"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 3, [Ingots.Nickel] = 1, [Ingots.Cobalt] = 2, [Ingots.Silicon] = 6 },
                ["AngleGrinder3"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                {
                    [Ingots.Iron] = 3, [Ingots.Nickel] = 1, [Ingots.Cobalt] = 1, [Ingots.Silicon] = 2,
                    [Ingots.Silver] = 2
                },
                ["AngleGrinder4"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                {
                    [Ingots.Iron] = 3, [Ingots.Nickel] = 1, [Ingots.Cobalt] = 1, [Ingots.Silicon] = 2,
                    [Ingots.Platinum] = 2
                },
                ["HandDrill"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 20, [Ingots.Nickel] = 3, [Ingots.Silicon] = 3 },
                ["HandDrill2"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 20, [Ingots.Nickel] = 3, [Ingots.Silicon] = 5 },
                ["HandDrill3"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 20, [Ingots.Nickel] = 3, [Ingots.Silicon] = 3, [Ingots.Silver] = 2 },
                ["HandDrill4"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 20, [Ingots.Nickel] = 3, [Ingots.Silicon] = 3, [Ingots.Platinum] = 2 },
                ["BasicHandHeldLauncher"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 30, [Ingots.Nickel] = 10, [Ingots.Cobalt] = 5 },
                ["AdvancedHandHeldLauncher"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 30, [Ingots.Nickel] = 10, [Ingots.Cobalt] = 5, [Ingots.Platinum] = 5 },
                ["SemiAutoPistol"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 1, [Ingots.Nickel] = FP("0.3") },
                ["FullAutoPistol"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = FP("1.5"), [Ingots.Nickel] = FP("0.5") },
                ["EliteAutoPistol"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                {
                    [Ingots.Iron] = 1, [Ingots.Nickel] = FP("0.4"), [Ingots.Platinum] = FP("0.5"), [Ingots.Silver] = 1
                },
                // MODDED TOOLS - TODO
                ["FlareGun"] = new Dictionary<Ingots, VRage.MyFixedPoint>()
                    { [Ingots.Iron] = 5, [Ingots.Nickel] = 1 }, // TODO
            };

        private readonly Dictionary<string, string> getProductType = new Dictionary<string, string>()
        {
            // VANILLA
            ["OxygenBottle"] = "OxygenContainerObject",
            ["HydrogenBottle"] = "GasContainerObject",
            ["ConstructionComponent"] = "Component",
            ["GirderComponent"] = "Component",
            ["MetalGrid"] = "Component",
            ["InteriorPlate"] = "Component",
            ["SteelPlate"] = "Component",
            ["SmallTube"] = "Component",
            ["LargeTube"] = "Component",
            ["MotorComponent"] = "Component",
            ["Display"] = "Component",
            ["BulletproofGlass"] = "Component",
            ["ComputerComponent"] = "Component",
            ["ReactorComponent"] = "Component",
            ["ThrustComponent"] = "Component",
            ["GravityGeneratorComponent"] = "Component",
            ["MedicalComponent"] = "Component",
            ["RadioCommunicationComponent"] = "Component",
            ["DetectorComponent"] = "Component",
            ["Canvas"] = "Component",
            ["ExplosivesComponent"] = "Component",
            ["SolarCell"] = "Component",
            ["PowerCell"] = "Component",
            ["ZoneChip"] = "Component",
            ["Datapad"] = "Datapad",
            ["AutomaticRifle"] = "PhysicalGunObject",
            ["RapidFireAutomaticRifle"] = "PhysicalGunObject",
            ["PreciseAutomaticRifle"] = "PhysicalGunObject",
            ["UltimateAutomaticRifle"] = "PhysicalGunObject",
            ["BasicHandHeldLauncher"] = "PhysicalGunObject",
            ["AdvancedHandHeldLauncher"] = "PhysicalGunObject",
            ["SemiAutoPistol"] = "PhysicalGunObject",
            ["FullAutoPistol"] = "PhysicalGunObject",
            ["EliteAutoPistol"] = "PhysicalGunObject",
            ["Welder"] = "PhysicalGunObject",
            ["Welder2"] = "PhysicalGunObject",
            ["Welder3"] = "PhysicalGunObject",
            ["Welder4"] = "PhysicalGunObject",
            ["AngleGrinder"] = "PhysicalGunObject",
            ["AngleGrinder2"] = "PhysicalGunObject",
            ["AngleGrinder3"] = "PhysicalGunObject",
            ["AngleGrinder4"] = "PhysicalGunObject",
            ["HandDrill"] = "PhysicalGunObject",
            ["HandDrill2"] = "PhysicalGunObject",
            ["HandDrill3"] = "PhysicalGunObject",
            ["HandDrill4"] = "PhysicalGunObject",
            ["NATO_25x184mmMagazine"] = "AmmoMagazine",
            ["Missile200mm"] = "AmmoMagazine",
            ["SemiAutoPistolMagazine"] = "AmmoMagazine",
            ["FullAutoPistolMagazine"] = "AmmoMagazine",
            ["ElitePistolMagazine"] = "AmmoMagazine",
            ["AutomaticRifleGun_Mag_20rd"] = "AmmoMagazine",
            ["RapidFireAutomaticRifleGun_Mag_50rd"] = "AmmoMagazine",
            ["PreciseAutomaticRifleGun_Mag_5rd"] = "AmmoMagazine",
            ["UltimateAutomaticRifleGun_Mag_30rd"] = "AmmoMagazine",
            ["AutocannonClip"] = "AmmoMagazine",
            ["LargeCalibreAmmo"] = "AmmoMagazine",
            ["MediumCalibreAmmo"] = "AmmoMagazine",
            ["LargeRailgunAmmo"] = "AmmoMagazine",
            ["SmallRailgunAmmo"] = "AmmoMagazine",
            ["Superconductor"] = "Component",
            // MODDED
            ["SmallCopperTube"] = "Component",
            ["StrongCopperPlate"] = "Component",
            ["Diode"] = "Component",
            ["Trinium"] = "Component",
            ["CeramicPlate"] = "Component",
            ["BrazingRod"] = "Component",
            ["FlareGun"] = "PhysicalGunObject",
            ["FlareClip"] = "AmmoMagazine",
            ["PrototechCoolingUnit"] = "Component",
            ["PrototechMachinery"] = "Component",
            ["AdvancedMotor"] = "Component",
            ["LiFePo4Cell"] = "Component",
            ["Sensor"] = "Component",
            ["Stroma_Sleeve"] = "Component",
            ["Resistor"] = "Component",
            ["SteelPulley"] = "Component",
            ["Rubber"] = "Component",
            ["SteelWire"] = "Component",
            ["EnergyCristal"] = "Component",
            ["GoldWire"] = "Component",
            ["LED"] = "Component",
            ["LithiumPowerCell"] = "Component",
            ["Transistor"] = "Component",
            ["SteelSpring"] = "Component",
            ["largehydrogeninjector"] = "Component",
            ["Plastic"] = "Component",
            ["SteelBolt"] = "Component",
            ["Reinforced_Mesh"] = "Component",
            ["CoolingHeatsink"] = "Component",
            ["PolyCarbonatePlate"] = "Component",
            ["LiSCell"] = "Component",
            ["BareBrassWire"] = "Component",
            ["CopperZincPlate"] = "Component",
            ["DenseSteelPlate"] = "Component",
            ["FaradiumRing"] = "Component",
            ["Flashpowder"] = "Component",
            ["TitaniumAlloyPlate"] = "Component",
            ["PrototechFrame"] = "Component",
            ["PrototechPanel"] = "Component",
            ["PrototechCapacitor"] = "Component",
            ["PrototechPropulsionUnit"] = "Component",
            ["PrototechCircuitry"] = "Component",
            ["KC_Component"] = "Component",
            ["ReinforcedPlate"] = "Component",
            ["LeadPlate"] = "Component",
            ["Circuit"] = "Component",
            ["CapacitorBank"] = "Component",
            ["HeatSink-T2"] = "Component",
            ["AluminiumPlate"] = "Component",
            ["LeadAcidCell"] = "Component",
            ["CopperWire"] = "Component",
            ["MediumCopperTube"] = "Component",
            ["DuraniumPlate"] = "Component",
            ["Neutronium"] = "Component",
            ["Brass"] = "Component",
            ["Nitrogen"] = "Component",
            ["Helium"] = "Component",
            ["Chlorine"] = "Component"
        };

        private readonly string[] componentPrefixes = new string[]
        {
            "Component",
            "AmmoMagazine",
            "PhysicalGunObject",
            "OxygenContainerObject",
            "GasContainerObject",
            "Datapad",
            "ConsumableItem" // Added for things like Medkits if they are assembled
        };

        private readonly string[] toolsPrefixes = new string[]
        {
            "PhysicalGunObject",
            "OxygenContainerObject",
            "GasContainerObject",
            "Datapad"
        };

        private readonly Dictionary<string, double> effectivenessMapping = new Dictionary<string, double>()
        {
            ["100"] = 1,
            ["109"] = Math.Pow(2, 1 / 8d),
            ["119"] = Math.Pow(2, 2 / 8d),
            ["130"] = Math.Pow(2, 3 / 8d),
            ["141"] = Math.Pow(2, 4 / 8d),
            ["154"] = Math.Pow(2, 5 / 8d),
            ["168"] = Math.Pow(2, 6 / 8d),
            ["183"] = Math.Pow(2, 7 / 8d),
            ["200"] = Math.Pow(2, 8 / 8d),
        };

        Dictionary<string, Dictionary<string, int>> blueprints = new Dictionary<string, Dictionary<string, int>>();
        private int maxComponentLength, maxIngotLength, maxOreLength;

        public Program()
        {
            // The constructor, called only once every session and
            // always before any other method is called. Use it to
            // initialize your script.
            //
            // The constructor is optional and can be removed if not
            // needed.
            //
            // It's recommended to set Runtime.UpdateFrequency
            // here, which will allow your script to run itself without a
            // timer block.
            maxComponentLength = 0;
            foreach (var name in componentTranslation.Values)
            {
                if (name.Length > maxComponentLength)
                    maxComponentLength = name.Length;
            }

            maxIngotLength = 0;
            foreach (var name in ingotTranslation.Values)
            {
                if (name.Length > maxIngotLength)
                    maxIngotLength = name.Length;
            }

            maxOreLength = 0;

            if (ingotDecimals < 0)
            {
                Echo("Error: ingotDecimals cannot be negative. Script needs to be restarted.");
                Runtime.UpdateFrequency = UpdateFrequency.None;
                return;
            }

            if (oreDecimals < 0)
            {
                Echo("Error: oreDecimals cannot be negative. Script needs to be restarted.");
                Runtime.UpdateFrequency = UpdateFrequency.None;
                return;
            }

            if (ingotWidth < ingotDecimals)
            {
                Echo("Error: ingotDigits cannot be less than ingotDecimals. Script needs to be restarted.");
                Runtime.UpdateFrequency = UpdateFrequency.None;
                return;
            }

            if (oreWidth < oreDecimals)
            {
                Echo("Error: oreDigits cannot be less than oreDecimals. Script needs to be restarted.");
                Runtime.UpdateFrequency = UpdateFrequency.None;
                return;
            }

            if (!string.IsNullOrEmpty(Storage))
            {
                var props = Storage.Split(';');
                Storage = "";

                try
                {
                    lcdName2 = props[0];
                    Runtime.UpdateFrequency = (UpdateFrequency)Enum.Parse(typeof(UpdateFrequency), props[1]);
                    effectivenessMultiplier = double.Parse(props[2]);
                    averageEffectivenesses = bool.Parse(props[3]);
                }
                catch (Exception)
                {
                    Echo("Error while trying to restore previous configuration. Script needs to be restarted.");
                    Runtime.UpdateFrequency = UpdateFrequency.None;
                    effectivenessMultiplier = 1;
                    averageEffectivenesses = true;
                    return;
                }
            }
        }

        private void SaveProperty(string s)
        {
            Storage += s + ";";
        }

        public void Save()
        {
            // Called when the program needs to save its state. Use
            // this method to save your state to the Storage field
            // or some other means.
            //
            // This method is optional and can be removed if not
            // needed.
            Storage = "";
            SaveProperty(lcdName2);
            SaveProperty(Runtime.UpdateFrequency.ToString());
            SaveProperty(effectivenessMultiplier.ToString());
            SaveProperty(averageEffectivenesses.ToString());
        }

        public void Main(string argument, UpdateType updateReason)
        {
            // The main entry point of the script, invoked every time
            // one of the programmable block's Run actions are invoked,
            // or the script updates itself. The updateSource argument
            // describes where the update came from. Be aware that the
            // updateSource is a  bitfield  and might contain more than
            // one update type.
            //
            // The method itself is required, but the arguments above
            // can be removed if not needed.
            if (updateReason != UpdateType.Update100 && !String.IsNullOrEmpty(argument))
            {
                try
                {
                    var spl = argument.Split(';');
                    if (spl.Length > 0)
                        lcdName2 = spl[0];
                    if (spl.Length > 4 && spl[1] != "")
                    {
                        effectivenessMultiplier = Math.Pow(2, int.Parse(spl[1]) / 8d);
                        averageEffectivenesses = false;
                    }
                    else
                    {
                        effectivenessMultiplier = 1;
                        averageEffectivenesses = true;
                    }
                }
                catch (Exception)
                {
                    Echo(
                        "Wrong argument(s). Format: [AssemblerGroupName];[LCDName1];[LCDName2];[LCDName3];[yieldPorts]");
                    Runtime.UpdateFrequency = UpdateFrequency.None;
                    return;
                }
            }

            lcd2 = GridTerminalSystem.GetBlockWithName(lcdName2) as IMyTextPanel;

            if (lcd2 == null)
            {
                Echo("Error: at least one valid LCD Panel must be specified.");
                Runtime.UpdateFrequency = UpdateFrequency.None;
                return;
            }

            LCDType type2;
            if ((type2 = CheckLCD(lcd2)) == LCDType.OTHER) lcd2 = null;

            Runtime.UpdateFrequency = UpdateFrequency.Update100;

            bool fromGroup = true;

            var assemblersGroup = GridTerminalSystem.GetBlockGroupWithName("");
            List<IMyAssembler> assemblers = new List<IMyAssembler>();
            if (assemblersGroup != null)
            {
                assemblersGroup.GetBlocksOfType<IMyAssembler>(assemblers);
            }
            else
            {
                GridTerminalSystem.GetBlocksOfType<IMyAssembler>(assemblers,
                    block => (block.CubeGrid == Me.CubeGrid || assemblersFromSubgrids) &&
                             (block.Enabled || !onlyEnabledAssemblers));
                fromGroup = false;
            }

            if (assemblers.Count == 0)
            {
                Echo(noAssembler + ".");
                WriteToAll(noAssembler);
                return;
            }

            List<IMyRefinery> allRefineries = new List<IMyRefinery>();
            GridTerminalSystem.GetBlocksOfType<IMyRefinery>(allRefineries,
                refinery => (refinery.CubeGrid == Me.CubeGrid || refineriesFromSubgrids) && refinery.Enabled);
            List<IMyRefinery> refineries = new List<IMyRefinery>();
            List<IMyRefinery> basicRefinerys = new List<IMyRefinery>();
            foreach (var x in allRefineries)
                if (x.BlockDefinition.SubtypeName.Contains("Blast") ||
                    x.BlockDefinition.SubtypeName.Contains("Basic")) // Broader check for modded basic refineries
                    basicRefinerys.Add(x);
                else
                    refineries.Add(x);

            if (averageEffectivenesses)
            {
                if (refineries.Count == 0)
                {
                    effectivenessMultiplier = 1;
                }
                else
                {
                    double sumEff = 0;
                    foreach (var r in refineries)
                    {
                        sumEff += GetRefineryEffectiveness(r);
                    }

                    effectivenessMultiplier = sumEff / refineries.Count;
                }
            }

            var cubeBlocks = new List<IMyCubeBlock>();
            GridTerminalSystem.GetBlocksOfType<IMyCubeBlock>(cubeBlocks,
                block => block.CubeGrid == Me.CubeGrid || inventoryFromSubgrids);

            Dictionary<string, VRage.MyFixedPoint> componentAmounts = new Dictionary<string, VRage.MyFixedPoint>();
            Dictionary<Ingots, VRage.MyFixedPoint> ingotAmounts = new Dictionary<Ingots, VRage.MyFixedPoint>();
            bool unknownIngotsOres = false;
            foreach (var b in cubeBlocks)
            {
                if (b.HasInventory)
                {
                    for (int i = 0; i < b.InventoryCount; i++)
                    {
                        var itemList = new List<MyInventoryItem>();
                        b.GetInventory(i).GetItems(itemList);
                        foreach (var item in itemList)
                        {
                            var type = item.Type.TypeId;
                            if (componentPrefixes.Contains(type.Replace("MyObjectBuilder_", "")))
                            {
                                AddCountToDict(componentAmounts, item.Type.SubtypeId, item.Amount);
                            }
                            else if (type.Equals("MyObjectBuilder_Ingot") || item.Type.SubtypeId.Contains("Ice"))
                            {
                                try
                                {
                                    AddCountToDict(ingotAmounts,
                                        (Ingots)Enum.Parse(typeof(Ingots), item.Type.SubtypeId), item.Amount);
                                }
                                catch (ArgumentException)
                                {
                                    Echo("WARNING: Unknown ingot: " + item.Type.SubtypeId);
                                    unknownIngotsOres = true;
                                }
                            }
                        }
                    }
                }
            }

            if (unknownIngotsOres)
            {
                Echo("WARNING: Unknown non-vanilla ores or ingots detected (not in script Enum list).");
            }

            Me.CustomData = "";

            string smallTitle, wideTitle;
            if (fromGroup)
            {
                smallTitle = string.Format(titleGroupSmallLCD, "", assemblers.Count);
                wideTitle = string.Format(titleGroup, "", assemblers.Count);
            }
            else
            {
                smallTitle = wideTitle = string.Format(titleAuto, assemblers.Count);
            }


            var compList = GetProductionComponents(assemblers);


            var ingotsList = GetTotalIngots(compList);
            List<KeyValuePair<Ingots, VRage.MyFixedPoint>> missingIngots =
                new List<KeyValuePair<Ingots, VRage.MyFixedPoint>>();
            string output = (type2 == LCDType.WIDE ? wideTitle : smallTitle) + "\n" + lcd2Title.ToUpper() + "\n\n";
            string decimalFmt = (ingotDecimals > 0 ? "." : "") + new string('0', ingotDecimals);
            for (int i = 0; i < ingotsList.Count; i++)
            {
                var ingot = ingotsList[i];
                var amountPresent = GetCountFromDic(ingotAmounts, ingot.Key);
                string ingotName = ingotTranslation[ingot.Key];
                string separator = " | ";
                string normalFmt = "{0:0" + decimalFmt + "}";
                string amountStr = string.Format(normalFmt, (decimal)amountPresent);
                string neededStr = string.Format(normalFmt, (decimal)ingot.Value);
                var missing = ingot.Value - amountPresent;
                missingIngots.Add(
                    new KeyValuePair<Ingots, VRage.MyFixedPoint>(ingot.Key, VRage.MyFixedPoint.Max(0, missing)));
                string missingStr = missing > 0 ? string.Format(normalFmt, (decimal)missing) : "";
                string warnStr = ">>", okStr = "";
                if (lcd2 != null && lcd2.Font.Equals(monospaceFontName))
                {
                    ingotName = String.Format("{0,-" + maxIngotLength + "}", ingotName);
                    separator = "|";
                    amountStr = FormatNumber(amountPresent, ingotWidth, ingotDecimals);
                    neededStr = FormatNumber(ingot.Value, ingotWidth, ingotDecimals);
                    missingStr = missing > 0
                        ? FormatNumber(missing, ingotWidth, ingotDecimals)
                        : new string(' ', ingotWidth);
                    warnStr = ">> ";
                    okStr = "   ";
                }

                output += String.Format("{0}{1} {2}{3}{4}{3}{5}\n", (missing > 0 ? warnStr : okStr), ingotName,
                    amountStr, separator, neededStr, missingStr);
            }

            if (lcd2 != null)
            {
                ShowAndSetFontSize(lcd2, output);
            }

            Me.CustomData += output + "\n\n";
        }


        private void AddCountToDict<T>(Dictionary<T, VRage.MyFixedPoint> dic, T key, VRage.MyFixedPoint amount)
        {
            if (dic.ContainsKey(key))
            {
                dic[key] += amount;
            }
            else
            {
                dic[key] = amount;
            }
        }

        private void AddCountToDict<T>(Dictionary<T, int> dic, T key, VRage.MyFixedPoint amount)
        {
            if (dic.ContainsKey(key))
            {
                dic[key] += amount.ToIntSafe();
            }
            else
            {
                dic[key] = amount.ToIntSafe();
            }
        }

        private VRage.MyFixedPoint GetCountFromDic<T>(Dictionary<T, VRage.MyFixedPoint> dic, T key)
        {
            if (dic.ContainsKey(key))
            {
                return dic[key];
            }

            return 0;
        }

        private void WriteToAll(string s)
        {
            if (lcd2 != null)
            {
                ShowAndSetFontSize(lcd2, s);
            }
        }

        private List<KeyValuePair<string, int>> GetProductionComponents(List<IMyAssembler> assemblers)
        {
            Dictionary<string, int> totalComponents = new Dictionary<string, int>();

            foreach (var x in getProductType)
            {
                if (x.Value == "Component" || (x.Value == "AmmoMagazine" && alwaysShowAmmos) ||
                    (toolsPrefixes.Contains(x.Value) && alwaysShowTools))
                    totalComponents["MyObjectBuilder_BlueprintDefinition/" + x.Key] = 0;
            }

            foreach (var assembler in assemblers)
            {
                List<MyProductionItem> items = new List<MyProductionItem>();
                assembler.GetQueue(items);
                foreach (var i in items)
                {
                    string key = i.BlueprintId.ToString();
                    if (getProductType.ContainsKey(StripDef(key)))
                        if (assembler.Mode == MyAssemblerMode.Assembly)
                            AddCountToDict(totalComponents, key, i.Amount);
                        else
                            AddCountToDict(totalComponents, key, -i.Amount); // disassembling = reclaiming resources
                }
            }

            var compList = totalComponents.ToList();
            // Safe translation lookup
            compList.Sort((x, y) =>
            {
                string nameX = componentTranslation.ContainsKey(StripDef(x.Key))
                    ? componentTranslation[StripDef(x.Key)]
                    : StripDef(x.Key);
                string nameY = componentTranslation.ContainsKey(StripDef(y.Key))
                    ? componentTranslation[StripDef(y.Key)]
                    : StripDef(y.Key);
                return string.Compare(nameX, nameY);
            });

            return compList;
        }

        private string StripDef(string str)
        {
            return str.Replace("MyObjectBuilder_BlueprintDefinition/", "");
        }

        private int GetWholeDigits(VRage.MyFixedPoint amt)
        {
            string amtStr = amt.ToString();
            int pointIdx = amtStr.IndexOf('.');
            if (pointIdx > -1)
            {
                return pointIdx;
            }

            return amtStr.Length;
        }

        private string FormatNumber(VRage.MyFixedPoint amt, int maxWidth, int maxDecimalPlaces)
        {
            int wholeDigits = GetWholeDigits(amt);
            string multiplier = " ";

            if (amt.ToString().Length > maxWidth - 1 && Math.Abs((float)amt) >= 1000)
            {
                multiplier = thousands;
                amt = amt * (1 / 1000f);
                wholeDigits = GetWholeDigits(amt);

                if (amt.ToString().Length > maxWidth - 1 && Math.Abs((float)amt) >= 1000)
                {
                    multiplier = millions;
                    amt = amt * (1 / 1000f);
                    wholeDigits = GetWholeDigits(amt);

                    if (amt.ToString().Length > maxWidth - 1 && Math.Abs((float)amt) >= 1000)
                    {
                        multiplier = billions;
                        amt = amt * (1 / 1000f);
                        wholeDigits = GetWholeDigits(amt);
                    }
                }
            }

            string amtStr = amt.ToString();
            int pointIdx = amtStr.IndexOf('.');
            maxDecimalPlaces = pointIdx == -1 ? 0 : Math.Min(maxDecimalPlaces, amtStr.Length - pointIdx - 1);
            string ret =
                string.Format(
                    "{0," + (maxWidth - 1) + ":F" +
                    Math.Max(0, Math.Min(maxWidth - wholeDigits - 2, maxDecimalPlaces)) + "}" + multiplier,
                    (decimal)amt);
            return ret;
        }

        private List<KeyValuePair<Ingots, VRage.MyFixedPoint>> GetTotalIngots(
            List<KeyValuePair<string, int>> components)
        {
            Dictionary<Ingots, VRage.MyFixedPoint> ingotsNeeded = new Dictionary<Ingots, VRage.MyFixedPoint>();

            if (showAllIngotsOres)
            {
                foreach (Ingots ing in Enum.GetValues(typeof(Ingots)))
                    ingotsNeeded[ing] = 0;
            }

            foreach (var pair in components)
            {
                string subtype = StripDef(pair.Key);
                if (componentsToIngots.ContainsKey(subtype))
                {
                    foreach (var ing in componentsToIngots[subtype])
                    {
                        AddCountToDict<Ingots>(ingotsNeeded, ing.Key,
                            ing.Value * (pair.Value / (float)ASSEMBLER_EFFICIENCY));
                    }
                }
            }

            var ingotsList = ingotsNeeded.ToList();
            ingotsList.Sort((x, y) => string.Compare(ingotTranslation[x.Key], ingotTranslation[y.Key]));
            return ingotsList;
        }

        private double GetRefineryEffectiveness(IMyRefinery r)
        {
            string info = r.DetailedInfo;

            int startIndex = info.IndexOf(effectivenessString) + effectivenessString.Length;
            if (startIndex < effectivenessString.Length) return effectivenessMapping["100"]; // Handle missing info

            string percStr = info.Substring(startIndex);
            int percentIndex = percStr.IndexOf("%");
            if (percentIndex == -1) return effectivenessMapping["100"];

            string perc = percStr.Substring(0, percentIndex).Trim();
            if (effectivenessMapping.ContainsKey(perc))
                return effectivenessMapping[perc];

            try
            {
                var matches = System.Text.RegularExpressions.Regex.Matches(info, @"\d+");
                if (matches.Count >= 6)
                {
                    perc = matches[5].Value;
                    if (effectivenessMapping.ContainsKey(perc))
                        return effectivenessMapping[perc];
                }
            }
            catch
            {
            }

            return effectivenessMapping["100"];
        }

        private struct Size
        {
            public int Width, Height;
        }

        private Size GetOutputSize(string text)
        {
            string[] lines = text.Split('\n');
            int i = lines.Length - 1;
            while (i >= 0 && string.IsNullOrWhiteSpace(lines[i]))
                i--;
            Size ret = new Size
            {
                Height = i + 1,
                Width = 0
            };
            foreach (var line in lines)
            {
                int len = line.Length;
                if (len > ret.Width)
                    ret.Width = len;
            }

            return ret;
        }

        private enum LCDType
        {
            NORMAL,
            WIDE,
            OTHER
        }

        private LCDType GetLCDType(IMyTextPanel lcd)
        {
            if (smallLCDs.Contains(lcd.BlockDefinition.SubtypeName))
                return LCDType.NORMAL;
            if (wideLCDs.Contains(lcd.BlockDefinition.SubtypeName))
                return LCDType.WIDE;
            return LCDType.OTHER;
        }

        private LCDType CheckLCD(IMyTextPanel lcd)
        {
            if (lcd == null)
                return LCDType.OTHER;
            var type = GetLCDType(lcd);
            if (type == LCDType.OTHER)
            {
                Echo(string.Format("Warning: {0} is an unsupported type of text panel (too small).", lcd.CustomName));
            }

            return type;
        }

        private void ShowAndSetFontSize(IMyTextPanel lcd, string text)
        {
            lcd.ContentType = VRage.Game.GUI.TextPanel.ContentType.TEXT_AND_IMAGE;
            lcd.WriteText(text);

            if (!autoResizeText)
                return;
            lcd.Font = monospaceFontName;

            Size size = GetOutputSize(text);
            if (size.Width == 0)
                return;

            LCDType type = GetLCDType(lcd);
            float maxWidth = (type == LCDType.WIDE ? wideLCDWidth : LCDWidth) * (1 - lcd.TextPadding * 0.02f);
            float maxHeight = (type == LCDType.WIDE ? wideLCDHeight : LCDHeight) * (1 - lcd.TextPadding * 0.02f);

            float maxFontSizeByWidth = maxWidth / size.Width;
            float maxFontSizeByHeight = maxHeight / size.Height;
            lcd.FontSize = Math.Min(maxFontSizeByWidth, maxFontSizeByHeight);
        }

        private string lcdName2 = "LCDAssemblerMissingIngots";
        private double effectivenessMultiplier = 1;
        private bool averageEffectivenesses = true;

        private IMyTextPanel  lcd2;
        private const float lcdSizeCorrection = 0.15f;

        private readonly string[] smallLCDs = new string[]
            { "SmallTextPanel", "SmallLCDPanel", "LargeTextPanel", "LargeLCDPanel" };

        private readonly string[] wideLCDs = new string[] { "SmallLCDPanelWide", "LargeLCDPanelWide" };

        private const float wideLCDWidth = 52.75f - lcdSizeCorrection,
            wideLCDHeight = 17.75f - lcdSizeCorrection,
            LCDWidth = wideLCDWidth / 2,
            LCDHeight = wideLCDHeight;
    }
}