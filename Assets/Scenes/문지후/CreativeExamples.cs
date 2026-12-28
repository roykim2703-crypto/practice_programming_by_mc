using System.Collections.Generic;

// Java Edition 26.4. 문자열의 대소문자와 따옴표를 그대로 채점한다.
// 값은 Unity 연습 화면에 보여 줄 결과 미리보기다.
internal static class CreativeExamples
{
    internal static readonly Dictionary<string, string> Preview = new()
    {
        // tellraw
        ["tellraw @s {\"text\":\"Hello!\"}"] = "Hello!",
        ["tellraw @a {\"text\":\"GG\",\"color\":\"gold\"}"] = "GG",
        ["tellraw @s {text:\"Ready?\",color:\"aqua\"}"] = "Ready?",
        ["tellraw @a {text:\"Go!\",bold:true,color:\"green\"}"] = "Go!",
        ["tellraw @s {text:\"Sneak\",italic:true,color:\"gray\"}"] = "Sneak",
        ["tellraw @a {text:\"Warning!\",color:\"red\",underlined:true}"] = "Warning!",
        ["tellraw @s {text:\"Echo\",color:\"#55FFAA\",bold:true}"] = "Echo",
        ["tellraw @s {\"text\":\"(x,y,z)\",\"color\":\"yellow\"}"] = "(x,y,z)",
        ["tellraw @s {text:\"[OK]\",color:\"green\",italic:false}"] = "[OK]",
        ["tellraw @a {text:\"Level \",extra:[{text:\"10\",color:\"gold\"}]}"] = "Level 10",
        ["tellraw @s {text:\"\",extra:[{text:\"A\"},{text:\"B\",bold:true}]}"] = "AB",
        ["tellraw @s {\"text\":\"HP \",\"extra\":[{\"text\":\"20\",\"color\":\"red\"}]}"] = "HP 20",
        ["tellraw @a {text:\"Hi \",extra:[{selector:\"@s\",color:\"aqua\"}]}"] = "Hi Player",
        ["tellraw @s {text:\"Map\",hover_event:{action:\"show_text\",value:{text:\"Open\"}}}"] = "Map",
        ["tellraw @s {text:\"Copy\",click_event:{action:\"copy_to_clipboard\",value:\"abc\"}}"] = "Copy",
        ["tellraw @s {text:\"[A] \",extra:[{text:\"(B)\",extra:[{text:\"!\"}]}]}"] = "[A] (B)!",

        // title
        ["title @s title {\"text\":\"Start!\"}"] = "Start!",
        ["title @a title {text:\"Victory\",color:\"gold\",bold:true}"] = "Victory",
        ["title @s actionbar {text:\"XP +5\",color:\"green\"}"] = "XP +5",
        ["title @a actionbar {\"text\":\"Run!\",\"color\":\"red\"}"] = "Run!",
        ["title @s title {text:\"Night\",color:\"blue\",italic:true}"] = "Night",
        ["title @s title {text:\"3\",extra:[{text:\"..\",color:\"gray\"}]}"] = "3..",
        ["title @a title {\"text\":\"Wave \",\"extra\":[{\"text\":\"1\",\"bold\":true}]}"] = "Wave 1",
        ["title @s actionbar {text:\"[\",extra:[{text:\"OK\",color:\"aqua\"},{text:\"]\"}]}"] = "[OK]",

        // give
        ["give @s paper[custom_name={text:\"Note\"}]"] = "Note",
        ["give @p diamond[custom_name={\"text\":\"Ice\",\"color\":\"aqua\"}] 3"] = "Ice x3",
        ["give @s stick[custom_name={text:\"Wand\",italic:false}]"] = "Wand",
        ["give @s apple[custom_data={fresh:true}] 4"] = "Apple x4",
        ["give @s book[lore=[{text:\"Page 1\"},{text:\"Page 2\"}]]"] = "Book",
        ["give @s stone[custom_data={pos:[I;1,2,3]}]"] = "Stone",
        ["give @s compass[custom_data={home:{x:0,y:64,z:0}}]"] = "Compass",
        ["give @s emerald[custom_data={key:{id:7,used:bool(0)}}]"] = "Emerald",
        ["give @s chest[custom_data={items:[{id:\"a\"},{id:\"b\"}]}]"] = "Chest",
        ["give @s bow[custom_name={text:\"Arc\"},custom_data={rank:2}]"] = "Arc",
        ["give @s iron_sword[unbreakable={},custom_name={text:\"Fang\"}]"] = "Fang",
        ["give @s map[custom_data={route:[[1,2],[3,4]]}]"] = "Map",
        ["give @s feather[custom_name={text:\"Sky\"},lore=[{text:\"Fly!\"}]]"] = "Sky",
        ["give @s clock[minecraft:custom_data={alarm:{on:bool(1),at:6000}}]"] = "Clock",

        // data
        ["data merge storage practice:lab {level:1}"] = "level = 1",
        ["data merge storage practice:lab {active:bool(1)}"] = "active = true",
        ["data merge storage practice:lab {p:{x:1,y:2,z:3}}"] = "p = (1,2,3)",
        ["data merge storage practice:lab {nums:[I;1,2,3]}"] = "nums = [1,2,3]",
        ["data merge storage practice:lab {bits:[B;1b,0b,1b]}"] = "bits = 101",
        ["data merge storage practice:lab {flags:[bool(0),bool(1)]}"] = "flags = 0,1",
        ["data merge storage practice:lab {team:{members:[{id:1},{id:2}]}}"] = "Team x2",
        ["data merge storage practice:lab {grid:[[1,0],[0,1]]}"] = "Grid 2x2",
        ["data merge storage practice:lab {a:{b:{c:{d:42}}}}"] = "d = 42",
        ["data modify storage practice:lab points set value [{x:1},{x:2}]"] = "Points x2",
        ["data modify storage practice:lab msg set value {text:\"(Hi)\",bold:bool(1)}"] = "(Hi)",
        ["data modify storage practice:lab key set value uuid(\"12345678-1234-1234-1234-123456789abc\")"] = "UUID",
        ["data merge storage practice:lab {lock:{open:bool(0),keys:[{n:1},{n:2}]}}"] = "Locked",
        ["data merge storage practice:lab {pos:[0.5d,64.0d,-2.5d],ok:bool(1)}"] = "Position saved",

        // execute
        ["execute as @a[limit=1] run tellraw @s {text:\"Hello\"}"] = "Hello",
        ["execute at @s run summon zombie ~ ~ ~"] = "Zombie",
        ["execute positioned ~ ~1 ~ run particle heart ~ ~ ~"] = "Heart",
        ["execute at @s run particle flame ~ ~1 ~"] = "Flame",
        ["execute as @p[distance=..8] run title @s title {text:\"Near\"}"] = "Near",
        ["execute at @s run summon lightning_bolt ~2 ~ ~"] = "Lightning",
        ["execute as @s at @s run tp @s ~ ~5 ~"] = "Teleport",
        ["execute as @a[sort=nearest,limit=1] run tellraw @s {\"text\":\"First!\"}"] = "First!",

        // particle
        ["particle heart ~ ~2 ~"] = "Heart",
        ["particle flame ~ ~1 ~ 0.2 0.3 0.2 0.01 12"] = "Flame",
        ["particle happy_villager ~ ~1 ~ 0.4 0.5 0.4 0 20"] = "Happy",
        ["particle dust{color:[1.0,0.2,0.4],scale:1.0} ~ ~1 ~"] = "Dust",

        // summon
        ["summon text_display ~ ~2 ~ {text:{\"text\":\"Hi\"}}"] = "Hi",
        ["summon text_display ~ ~1 ~ {text:{text:\"Shop\",color:\"gold\"},billboard:\"center\"}"] = "Shop",
        ["summon text_display ~ ~2 ~ {text:{text:\"Spawn\",bold:true},shadow:true}"] = "Spawn",
        ["summon text_display ~ ~ ~ {text:{text:\"[\",extra:[{text:\"X\"},{text:\"]\"}]}}"] = "[X]",
    };
}
