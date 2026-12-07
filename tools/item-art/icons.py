"""Every item icon as a 16×16 grid in palette characters (palette.py), keyed by its icon key: the
item key (col.galet, cos.accessory.noeud) or set.<set key>. GROUPS orders them into the batches
the owner judges, one sheet each. name and unicode are only for the sheet: the bot's catalog is
the truth for both."""
from dataclasses import dataclass


@dataclass(frozen=True)
class Icon:
    name: str
    unicode: str
    grid: tuple


ICONS: dict = {}
GROUPS: dict = {}


def icon(group, key, name, unicode, *rows):
    assert key not in ICONS, f"{key} drawn twice"
    ICONS[key] = Icon(name, unicode, tuple(rows))
    GROUPS.setdefault(group, []).append(key)


# ---- Cailloux ---------------------------------------------------------------------------------

icon("cailloux", "col.galet", "Galet", "🪨",
     "................",
     "................",
     "................",
     ".....######.....",
     "...##ssssGG##...",
     "..#sswwssGGGG#..",
     ".#swwssGGGGsgg#.",
     ".#ssGGGGGGsggg#.",
     ".#sGGGGGGsgggk#.",
     ".#GGGGGGsggggk#.",
     "..#gGGGsgggkk#..",
     "...##ggskkk##...",
     ".....######.....",
     "................",
     "................",
     "................")

icon("cailloux", "col.caillou_plat", "Caillou plat", "🥏",
     "................",
     "................",
     "................",
     ".....######.....",
     "...##sssssh##...",
     "..#sswwsshhhG#..",
     ".#swwsshhhGGGG#.",
     ".#sshhhhGGGGGG#.",
     ".#GhhGGGGGGGgG#.",
     "..#ggggggggkk#..",
     "...##kkkkkk##...",
     ".....######.....",
     "................",
     "................",
     "................",
     "................")

icon("cailloux", "col.silex", "Silex", "🔪",
     "................",
     ".......#........",
     "......#s#.......",
     ".....#sws#......",
     ".....#sGG#......",
     "....#swsGg#.....",
     "....#GsGgG#.....",
     "...#swsGgGg#....",
     "...#GsGsGgg#....",
     "..#swGsGgGgk#...",
     "..#GsGsGgGgk#...",
     ".#swsGsGgGgkk#..",
     ".#sG##GGg##kk#..",
     "..##.#Ggk#.##...",
     "......###.......",
     "................")

icon("cailloux", "col.quartz", "Quartz", "🔷",
     "................",
     ".....##.........",
     "....#ww#........",
     "...#wwsh#.......",
     "..#wwwshh#......",
     "..#wwwshD####...",
     "..#wwwshD#wsh#..",
     "..#wswshD#wsh#..",
     "..#wwwshD#wsD#..",
     "..#wwsshD#whD#..",
     "..#wwwshD#shD#..",
     "..#swwshD#shD#..",
     "..#sswsDD#sDD#..",
     "..#ssssDD#sDd#..",
     "...##########...",
     "................")

icon("cailloux", "col.agate", "Agate", "🟠",
     "................",
     "................",
     "....#####.......",
     "...#UUUUU###....",
     "..#UURRRRUUU#...",
     ".#UURAAAARRRU#..",
     ".#URAAooooAARU#.",
     ".#URAooaaaoARU#.",
     ".#URAoaswaoARU#.",
     ".#URAoassaoARU#.",
     "..#URAooaooARU#.",
     "...#URAAoAARU#..",
     "....##URRRU##...",
     "......#####.....",
     "................",
     "................")

icon("cailloux", "col.amethyste", "Améthyste", "🟣",
     "................",
     "................",
     ".....######.....",
     "...##sGGGGg##...",
     "..#sGGGGGGGgg#..",
     ".#sGGICIInCggk#.",
     ".#sGICCnnCCngk#.",
     ".#GgICnVVnCngk#.",
     ".#GgCnVqqVnCgk#.",
     ".#GgCnVqqVnngk#.",
     ".#GgnCnVVnnVgk#.",
     "..#ggnnCnnVgk#..",
     "...#gkkkkkkk#...",
     "....########....",
     "................",
     "................")

icon("cailloux", "col.opale", "Opale", "🌈",
     "................",
     "................",
     ".....######.....",
     "...##bBBbbb##...",
     "..#bhwBxxbbbP#..",
     ".#bhwBxxlbiibP#.",
     ".#bBBxlLbbiiPP#.",
     ".#bbxlbbyybbPP#.",
     ".#biibbyyBxbPP#.",
     ".#biibbbBxxPPp#.",
     "..#PbbllbbPPp#..",
     "...##PPllpp##...",
     ".....######.....",
     "................",
     "................",
     "................")

icon("cailloux", "col.meteorite", "Météorite", "☄️",
     "................",
     "............##..",
     "...........#ww#.",
     "..........#yyw#.",
     ".........#ayy#..",
     ".....####Eaay#..",
     "...##GGGEEaa#...",
     "..#GsGGgEEa#....",
     ".#GswGgGgR#.....",
     ".#GsGkgGgk#.....",
     ".#GGgGGgkg#.....",
     ".#GgGkggkk#.....",
     "..#ggggkk#......",
     "...######.......",
     "................",
     "................")


def recolour(key, mapping, glints=()):
    """Another icon's grid with its colours swapped (mapping: char → char) and a few pixels set:
    glints is (x, y, char)."""
    rows = [list(r) for r in ICONS[key].grid]
    rows = [[mapping.get(c, c) for c in r] for r in rows]
    for x, y, c in glints:
        rows[y][x] = c
    return ["".join(r) for r in rows]


# ---- Nature -----------------------------------------------------------------------------------

icon("nature", "col.feuille_chene", "Feuille de chêne", "🍂",
     "................",
     ".........##.....",
     ".....####AA#....",
     "....#AAA#Aao#...",
     "...##AaaaAoao#..",
     "..#A##aaaoooo#..",
     "..#AaAAaoaa##...",
     "..#Aaaaoaaao#...",
     "...#aaRaoaao#...",
     "..#aaRaaa#oo#...",
     "..#aRoaaa###....",
     "..#Rao#ooo#.....",
     ".#R###.###......",
     "..#.............",
     "................",
     "................")

icon("nature", "col.gland", "Gland", "🌰",
     "................",
     ".......#........",
     "......#u#.......",
     "......#uU#......",
     "....##JjjU##....",
     "...#JJjUjjUu#...",
     "..#JjUjjUjjUu#..",
     "..#UUuuuuuuuu#..",
     "...#AwaaoooR#...",
     "...#AwaoooRR#...",
     "...#AaaoooRR#...",
     "....#aaooRR#....",
     ".....#aoRR#.....",
     "......#RR#......",
     ".......##.......",
     "................")

icon("nature", "col.plume", "Plume", "🪶",
     "................",
     "...........##...",
     ".........##ww#..",
     "........#wwwGs#.",
     ".......#wwwGsG#.",
     "......#wwwGsG#..",
     ".....#wwwGsG#...",
     "....#wwwGs##....",
     "...#wwwGsG#.....",
     "...#wwGsG#......",
     "..#swGs##.......",
     "..#sG##.........",
     "...##...........",
     "..#.............",
     "................",
     "................")

icon("nature", "col.trefle", "Trèfle", "☘️",
     "................",
     "......#####.....",
     ".....#llLLL#....",
     ".....#lLLLL#....",
     ".....#LLLLt#....",
     "..####LLtt####..",
     ".#llLL#Lt#lLLL#.",
     ".#lLLLt##LLLLt#.",
     ".#LLLLtt#LLLtt#.",
     "..#LLtt##Ltt##..",
     "...#####L####...",
     ".......#L#......",
     ".......#L#......",
     "........#L#.....",
     ".........#......",
     "................")

icon("nature", "col.pomme_pin", "Pomme de pin", "🌲",
     "................",
     ".......##.......",
     ".....##uu##.....",
     "....#JJuJJu#....",
     "...#jUujUujU#...",
     "..#uJJuJJuJJu#..",
     "..#UjUujUujUu#..",
     "..#JJuJJuJJuJ#..",
     "..#jUujUujUuj#..",
     "...#uJJuJJuJ#...",
     "...#UjUujUuj#...",
     "....#JJuJJu#....",
     ".....#UujU#.....",
     "......#uu#......",
     ".......##.......",
     "................")

icon("nature", "col.coquille_escargot", "Coquille d'escargot", "🐌",
     "................",
     "......####......",
     "....##ARRR##....",
     "...#ARRRARRR#...",
     "..#ARRAAAaaRR#..",
     "..#ARwARRRaaR#..",
     ".#ARAARRaRRaoR#.",
     ".#ARAARaaaRooR#.",
     ".#ARAaRRRaRooR#.",
     ".#ARRaaaaoRooR#.",
     "..#aRRaaoRRoo#..",
     "..#aaRRRRRooR#..",
     "...#aaoooooR#...",
     "....##oooo##....",
     "......####......",
     "................")


icon("nature", "col.trefle_quatre", "Trèfle à quatre feuilles", "🍀",
     "................",
     "......####......",
     ".....#lwlL#.....",
     ".....#llLL#.....",
     "..####lLLt####..",
     ".#lYlL#lL#lYlL#.",
     ".#llLLtLLtlLLt#.",
     ".#LLLttLtLLLtt#.",
     "..#Ltt#tt#Ltt#..",
     "...###lLLt###...",
     ".....#lLLt#.....",
     ".....#LLtt#.....",
     "......####......",
     "................",
     "................",
     "................")

icon("nature", "col.plume_doree", "Plume dorée", "✨",
     *recolour("col.plume", {"w": "y", "s": "a", "G": "o", "j": "o"},
               glints=[(11, 2, "w"), (9, 4, "w"), (7, 6, "w"), (5, 8, "w")]))


# ---- Trésors ----------------------------------------------------------------------------------

icon("tresors", "col.bouton", "Bouton", "🔘",
     "................",
     "................",
     ".....######.....",
     "....#ffEEEE#....",
     "...#fEEEEEEc#...",
     "..#fEEEEEEEEc#..",
     "..#fEE#EE#EEc#..",
     "..#fEEEEEEEEc#..",
     "..#EEEEEEEEcc#..",
     "..#EEE#EE#Ecc#..",
     "..#EEEEEEEccr#..",
     "...#cEEEccrr#...",
     "....#ccrrrr#....",
     ".....######.....",
     "................",
     "................")

icon("tresors", "col.bille", "Bille", "🔮",
     "................",
     "......####......",
     "....##hhhB##....",
     "...#hhhhhBBB#...",
     "..#hhwwhBBBBb#..",
     "..#ffwfhBBBbb#..",
     ".#hfhhffBBBbbP#.",
     ".#fhhhBfBBbbbc#.",
     ".#fhBBBBfbbbPc#.",
     ".#BBBBBBEEbbcP#.",
     "..#BBBBbbEEcc#..",
     "..#BBbbbbbcPP#..",
     "...#bbbbPPPP#...",
     "....##PPPP##....",
     "......####......",
     "................")

icon("tresors", "col.cle_rouillee", "Clé rouillée", "🗝️",
     "................",
     "................",
     "................",
     "................",
     "...####.........",
     "..#aUao#........",
     ".#aa##oR######..",
     ".#ao##oaaUaaaa#.",
     ".#aooooRooUoRo#.",
     "..#oRRR###oRoR#.",
     "...####..#oR#R#.",
     "..........##.#..",
     "................",
     "................",
     "................",
     "................")

icon("tresors", "col.piece_ancienne", "Pièce ancienne", "🪙",
     "................",
     "......####......",
     "....##yyyy##....",
     "...#yyyyyyaa#...",
     "..#yyooAAooaa#..",
     "..#yoAAAAaaaa#..",
     ".#yyoAAAaaaaoo#.",
     ".#yyAAA##aoooo#.",
     ".#yyAAa##ooooo#.",
     ".#yyoaaaoooaoo#.",
     "..#aoaaooooao#..",
     "..#aaaaooaaoo#..",
     "...#aaoooooo#...",
     "....##oooo##....",
     "......####......",
     "................")

icon("tresors", "col.bague", "Bague", "💍",
     "................",
     ".......##.......",
     "......#wx#......",
     ".....#wxxB#.....",
     ".....#xxBb#.....",
     "......#Bd#......",
     "....##yaao##....",
     "...#yyya#aoo#...",
     "..#ya###.##oR#..",
     ".#ya#......#oR#.",
     ".#ya#......#oR#.",
     "..#ao######oR#..",
     "...#aoooooRR#...",
     "....#RRRRRR#....",
     ".....######.....",
     "................")

icon("tresors", "col.boussole", "Boussole", "🧭",
     "................",
     ".....######.....",
     "....#aaaaaa#....",
     "...#aaawwaoo#...",
     "..#aawwEEwwoo#..",
     ".#aawwwEEwwwoo#.",
     ".#aawwwEEwwsoR#.",
     ".#awwwwE#wsssR#.",
     ".#awwww#GssssR#.",
     ".#aawwwGGsssRR#.",
     ".#aowwwGGsssRR#.",
     "..#oowsGGssRR#..",
     "...#ooossRRR#...",
     "....#oRRRRR#....",
     ".....######.....",
     "................")

icon("tresors", "col.carte_tresor", "Carte au trésor", "🗺️",
     "................",
     "................",
     "..##........##..",
     ".#JJ########JU#.",
     ".#jJwwwwwwwwjU#.",
     ".#jJwwwwEwEJjU#.",
     ".#jJwwwJwEwwjU#.",
     ".#jJwwwwEwEwjU#.",
     ".#jJwwwowwwwjU#.",
     ".#jJwwowwJwwjU#.",
     ".#jJwowwwwwwjU#.",
     ".#jJJJJJJJJJjU#.",
     ".#JU########jU#.",
     "..##........##..",
     "................",
     "................")

icon("tresors", "col.couronne", "Couronne", "👑",
     "................",
     "................",
     "..#....##....#..",
     ".#w#..#ww#..#w#.",
     ".#y#.#yyaa#.#o#.",
     ".#ya##yyaa##ao#.",
     ".#yya#yaao#aao#.",
     ".#yyaayaaoaaao#.",
     ".#yyyyaaaaaaoo#.",
     ".#yEyyaBBaaEao#.",
     ".#yyyaaaaaaaoo#.",
     ".#aaaaaaaaaooR#.",
     ".#oooooooooRRR#.",
     "..############..",
     "................",
     "................")


# ---- Saisons ----------------------------------------------------------------------------------

icon("saisons", "col.primevere", "Primevère", "🌼",
     "................",
     ".......##.......",
     "......#ww#......",
     "...###wyya###...",
     "..#ww#wyya#ya#..",
     ".#wyyy#ya#yyaa#.",
     ".#wyyyyfoyyyaa#.",
     "..#yyyfooRyaa#..",
     "...##yaoRRa##...",
     "...#yyaaaayy#...",
     "..#wyyy##ayya#..",
     "..#yyya##aaao#..",
     "...#yaa#.#ao#...",
     "....###...##....",
     "................",
     "................")

icon("saisons", "col.cerise", "Cerise", "🍒",
     "................",
     ".........###....",
     "........#llL#...",
     ".......#L#LLt#..",
     "......#L#L###...",
     ".....#L##L#.....",
     "....#L#..#L#....",
     "...##L#..#L##...",
     "..#EEEE##EEEE#..",
     ".#EIwEEcEIwEEc#.",
     ".#EIIEEcEIIEEc#.",
     ".#EEEEccEEEEcc#.",
     ".#cEEccrcEEccr#.",
     "..#ccrr##ccrr#..",
     "...####..####...",
     "................")

icon("saisons", "col.coquelicot", "Coquelicot", "🌺",
     "................",
     "....########....",
     "...#fEEEEEcc#...",
     "..#fEE#kk#Ecc#..",
     ".#fEEkk#kkkEcc#.",
     ".#fEEE#kk#EEcc#.",
     "..#fEEEEEEEcc#..",
     "...#cEEEEccr#...",
     "....##rL####....",
     "....###L#.......",
     "...#lL#L#.......",
     "...#LLLL#.......",
     "....###L#.......",
     "......#L#.......",
     ".......#........",
     "................")

icon("saisons", "col.coquillage", "Coquillage", "🐚",
     "................",
     "...##########...",
     "..#IIi#iii#iC#..",
     ".#IIIi#iii#iCC#.",
     ".#IIIi#iii#iCC#.",
     ".#IIIi#iii#iCC#.",
     "..#IIIi#i#iCC#..",
     "..#IIIi#i#iCC#..",
     "...#IIi#i#iC#...",
     "....#Ii#i#C#....",
     "....##iI#C##....",
     "...#IIiiiCCC#...",
     "...#iiiiCCCC#...",
     "....########....",
     "................",
     "................")

icon("saisons", "col.chataigne", "Châtaigne", "🌰",
     "................",
     ".......#........",
     "......#J#.......",
     "......#oR#......",
     ".....#foRR#.....",
     "....#fooRRZ#....",
     "...#fwooRRZZ#...",
     "..#fwoooRRRZZ#..",
     ".#fooooooRRRZZ#.",
     ".#foooooRRRZZZ#.",
     ".#JJJJwJJjjjjU#.",
     ".#JJjJjjjjjjUU#.",
     "..#jJjjjjjUUU#..",
     "...#UUUUUUUU#...",
     "....########....",
     "................")

icon("saisons", "col.citrouille", "Citrouille", "🎃",
     "................",
     "........#.......",
     ".......#L#......",
     "....###Lt###....",
     "...#aAoAAoAa#...",
     "..#aAoAyAAoAa#..",
     ".#aAoAyAAAoaAo#.",
     ".#aAoAAAAAoaao#.",
     ".#aAoAAAAaoaao#.",
     ".#aaoAAAaaoaao#.",
     "..#aoaAaaaoao#..",
     "...#RoaaaaoR#...",
     "....#RRRRRR#....",
     ".....######.....",
     "................",
     "................")

icon("saisons", "col.flocon", "Flocon", "❄️",
     "................",
     ".......#........",
     "......#x#.......",
     "....##hwh##.....",
     "...#B##w##B#....",
     "...##h#w#h##....",
     "..#h##hwh##h#...",
     ".#xwwwwxwwwwx#..",
     "..#h##hwh##h#...",
     "...##h#w#h##....",
     "...#B##w##B#....",
     "....##hwh##.....",
     "......#x#.......",
     ".......#........",
     "................",
     "................")

icon("saisons", "col.cristal_givre", "Cristal de givre", "💎",
     "................",
     "........#.......",
     ".......#w#......",
     "...#..#xwB#..#..",
     "..#w#.#xwB#.#w#.",
     "..#xw##xwB##Bb#.",
     "..#xw##xwB##Bb#.",
     "...#xw#xwB#Bb#..",
     "...#xw#xwB#Bb#..",
     "....#xwxwBBb#...",
     "....#xwxwBBb#...",
     ".....#xxwBb#....",
     ".....#dBBbd#....",
     "......#ddd#.....",
     ".......###......",
     "................")


# ---- Insectes ---------------------------------------------------------------------------------

icon("insectes", "col.fourmi", "Fourmi", "🐜",
     "................",
     "................",
     "................",
     "................",
     "...#.......##...",
     "...##..##.#fo#..",
     "..#fo##fo#fooR#.",
     ".#fooooooRfooR#.",
     ".#ooR#oRR#ooRR#.",
     "..###.###.#RR#..",
     ".....#.#.#.##...",
     "....#..#..#.....",
     "................",
     "................",
     "................",
     "................")

icon("insectes", "col.mouche", "Mouche", "🪰",
     "................",
     ".....######.....",
     "....#fEkkEc#....",
     "....#EEkkEc#....",
     "...###gGGg###...",
     "..#hhgGGGGghh#..",
     ".#hhshgGGghshh#.",
     ".#hsshkggkhssh#.",
     ".#hsshgkkghssh#.",
     "..#hshkggkhsh#..",
     "...#hhgkkghh#...",
     "....###kk###....",
     "....#..##..#....",
     "................",
     "................",
     "................")

icon("insectes", "col.moustique", "Moustique", "🦟",
     "................",
     "................",
     "......###.......",
     ".....#shh#......",
     ".....#shhh#.....",
     "...##gGshh####..",
     "..#GgGGgkskskk#.",
     "..#kk#kgkskks#..",
     "...##########...",
     "....#..#..#.....",
     "...#...#...#....",
     "...#...#....#...",
     "..#....#....#...",
     "................",
     "................",
     "................")

icon("insectes", "col.chenille", "Chenille", "🐛",
     "................",
     ".....######.....",
     "....#YYllYY#....",
     "...#lllLLlll#...",
     "..#YlLttttLlY#..",
     "..#llt####tlL#..",
     ".#YlL#....#LlY#.",
     ".#lLt#....#lLl#.",
     ".#Yll#....#tlY#.",
     ".#lLt#...#yyya#.",
     "..#lt#...#y#ya#.",
     "...###...#yaao#.",
     "..........####..",
     "................",
     "................",
     "................")

icon("insectes", "col.coccinelle", "Coccinelle", "🐞",
     "................",
     "......###.......",
     ".....#kkk#......",
     "....#kwkwk#.....",
     "...#IIE#Ecc#....",
     "..#IIEE#EEEc#...",
     ".#I##EE#E##Ec#..",
     ".#I##EE#E##Ec#..",
     ".#EEEEE#EEEcc#..",
     ".#EEEEE#EEccc#..",
     ".#E##EE#EE##c#..",
     ".#E##EE#EE##c#..",
     "..#EEEE#Eccc#...",
     "...#cEE#cc##....",
     "....######......",
     "................")

icon("insectes", "col.grillon", "Grillon", "🦗",
     "................",
     "................",
     ".....##.........",
     "....#tt#.....#..",
     "....#tLt#...#...",
     "...##tLLt####...",
     "..####tLLtlLL#..",
     ".#lllllLLtlL#L#.",
     ".#lLLLLLLLLLLL#.",
     ".#LLtLtLtLLLL#..",
     "..###########...",
     ".......#...#....",
     "................",
     "................",
     "................",
     "................")

icon("insectes", "col.abeille", "Abeille", "🐝",
     "................",
     "................",
     ".....##..##.....",
     "....#hw##hw#....",
     "...#hwwhhwwh#...",
     "...#hwwhhwwh#...",
     "...##hhyyhh##...",
     "..#kkyy#yy#ya#..",
     ".#kkkyy#yy#aa#..",
     ".#kkkya#ya#aa#..",
     "..#kkaa#aa#ao#..",
     "...##########...",
     "................",
     "................",
     "................",
     "................")

icon("insectes", "col.morpho_bleu", "Morpho bleu", "🦋",
     "................",
     "................",
     "..##.#....#.##..",
     ".#dd########dd#.",
     ".#dwdd#kg#ddwd#.",
     ".#dxBBdkgdBBxd#.",
     ".#dxxBBkgBBxxd#.",
     ".#dBxBbkgbBxBd#.",
     ".#dbBbbkgbbBbd#.",
     "..#ddbdkgdbdd#..",
     "...#dBBkgBBd#...",
     "..#dxBbkgbBxd#..",
     "..#dBbdkgdbBd#..",
     "...#ddd##ddd#...",
     "....###..###....",
     "................")


# ---- Sets -------------------------------------------------------------------------------------

icon("sets", "set.cailloux", "Cailloux", "🪨",
     "................",
     "................",
     "................",
     "................",
     "....####........",
     "...#sssG#.##....",
     "..#sssGGG#JJ##..",
     "..#ssGGGG#Jjjj#.",
     "..#sGGGG#Jjjjj#.",
     "..#GGGGg#jjjjU#.",
     "...#G######jUU#.",
     "....#wwsss#UU#..",
     "....#wsssGG##...",
     ".....#ssGG#.....",
     "......####......",
     "................")

icon("sets", "set.nature", "Nature", "🍂",
     "................",
     "....##..........",
     "...#AR#.........",
     "..#AaRa#........",
     ".#AAaRao#.......",
     "..#AaRo##.#.....",
     ".#AAaRaoo#U##...",
     ".#AaaRaoo#jUj#..",
     "..#aaRoo#jUjUj#.",
     ".#AaaRao#####U#.",
     "..#aaRoo#Aaoo#..",
     "...#aRo#aaooRR#.",
     "....#R##aooRR#..",
     "....#R#.#oRRR#..",
     ".....#...####...",
     "................")

icon("sets", "set.tresors", "Trésors", "💎",
     "................",
     "..############..",
     ".#UUaUUUUUUaUU#.",
     ".#UUaUUUUUUaUU#.",
     ".#uuauuuuuuauu#.",
     ".#uuauuuuuuauu#.",
     "..############..",
     "..#yyayyayyay#..",
     ".#a##########a#.",
     ".#UUaUUyyUUaUU#.",
     ".#UUaUUyyUUaUU#.",
     ".#uuauuuuuuauu#.",
     ".#uuauuuuuuauu#.",
     ".#uuauuuuuuauu#.",
     "..############..",
     "................")

icon("sets", "set.saisons", "Saisons", "❄️",
     "................",
     ".....######.....",
     "....#ll##aa#....",
     "...#lll##aaa#...",
     "..#lllL##aaaa#..",
     ".#lllLL##yaaaa#.",
     ".#llLLL##yyaaa#.",
     ".##############.",
     ".##############.",
     ".#hhhww##aaaoo#.",
     ".#hhhhw##aaooo#.",
     "..#hhhh##aooo#..",
     "...#hhh##ooo#...",
     "....#hh##oo#....",
     ".....######.....",
     "................")

icon("sets", "set.insectes", "Insectes", "🐞",
     "................",
     "....########....",
     "...#jjjjjjjj#...",
     "...#UUUUUUUU#...",
     "...##########...",
     "...#sshhhhhD#...",
     "..#swshhhhhDD#..",
     "..#swshhhhhDD#..",
     "..#swskkkhhDD#..",
     "..#sIEE#EEEDD#..",
     "..#sE#E#E#EDD#..",
     "..#sEEE#EEcDD#..",
     "..#sscc#cchDD#..",
     "...#sshhhhhD#...",
     "....########....",
     "................")

icon("sets", "set.champignons", "Champignons", "🍄",
     "................",
     "................",
     "................",
     "...#####.####...",
     "..#EwEEE#aaao#..",
     "..#EEEwc#aaooR#.",
     "..#EEEcc#aooRR#.",
     "...#####aooRRR#.",
     "..##ws########..",
     ".#UU##UUUU##UU#.",
     ".#jJjJjJjJjJjJ#.",
     "..#jJjJjJjJjJ#..",
     "..#JjJjJjJjJj#..",
     "...#JjJjJjJj#...",
     "....########....",
     "................")


# ---- Thèmes ------------------------------------------------------------------------------------

icon("themes", "cos.theme.prairie", "Prairie", "🌿",
     "................",
     "................",
     "....#......#....",
     "...#l#.#..#w#...",
     "...#l##l##wyw#..",
     "..#lL##l#.#w##..",
     "..#lL#lL#.#L#l#.",
     ".#llL#lLl#lLlL#.",
     ".#lLLllLLllLlL#.",
     ".#lLLLLLLLLLLt#.",
     ".#LLLLLLLLLLtt#.",
     ".#LLLLLLLLLttt#.",
     "..#tLLLLLLttt#..",
     "...##########...",
     "................",
     "................")

icon("themes", "cos.theme.aurore", "Aurore", "🌸",
     "................",
     ".......##.......",
     "...#..#yy#..#...",
     "..#y#.#yy#.#y#..",
     "...#y#.##.#y#...",
     "....#.####.#....",
     "..##.#wyyA#.##..",
     ".#yy#wyyyyA#yy#.",
     "..##yyyyyAAa##..",
     "..#AAAAAAAAAa#..",
     ".#IIIIiiiiIIII#.",
     ".#iiCCCyyCCCii#.",
     ".#CCrrraarrrCC#.",
     ".#rrrrrrrrrrrr#.",
     "..############..",
     "................")

icon("themes", "cos.theme.ocean", "Océan", "🌊",
     "................",
     "................",
     "........###.....",
     "......##www##...",
     ".....#wxxBxxw#..",
     "....#wxBBBbBxw#.",
     "..##bwxBdddBxw#.",
     ".#BbBwBBdddBBw#.",
     ".#bBBwBbddd###..",
     ".#BBBwxBBBBwww#.",
     ".#BBBbwxBBbBBB#.",
     ".#BBbBBwBbBBBB#.",
     ".#DDDDDDDDDDDD#.",
     ".#DDDDDDDDDDDD#.",
     "..############..",
     "................")

icon("themes", "cos.theme.braises", "Braises", "🔥",
     "................",
     ".......#........",
     "......#E#.......",
     ".....#EE#.......",
     ".....#EaE#.#....",
     "....#EaaE##E#...",
     "....#EayaE#E#...",
     "...#EayyaEEE#...",
     "...#EayyyaaE#...",
     "..#EaayyyyaE#...",
     "..#EaaywyyaaE#..",
     ".#cRcEaaaaEcRc#.",
     ".#RcaRcRRcRacR#.",
     "..#RRRRRRRRRR#..",
     "...##########...",
     "................")

icon("themes", "cos.theme.foret", "Forêt", "🌲",
     "................",
     "......#.........",
     ".....#L#........",
     "....#lLt#.......",
     "....#lLt#.......",
     "...#LLttt#.#....",
     "...#llLtt##L#...",
     "...#lLLtt#Lt#...",
     "..#LLtttt#Ltt#..",
     "..#llLLtt#LtT#..",
     "..#llLLLt#ttT#..",
     ".#LLLttttt#tTT#.",
     "..####U###Uu##..",
     ".....#U#.#Uu#...",
     "......#...##....",
     "................")

icon("themes", "cos.theme.lavande", "Lavande", "💜",
     "................",
     ".......##.......",
     "......#hb#......",
     ".....#hbPb##....",
     "....#hb#L#bP#...",
     ".....#hbLbP#....",
     "....#hb#L#bP#...",
     ".....#hbLbP#....",
     "....#hb#L#bP#...",
     ".....###L###....",
     "....#ll#L#ll#...",
     ".....#llLll#....",
     "......##L##.....",
     ".......#L#......",
     "........#.......",
     "................")

icon("themes", "cos.theme.desert", "Désert", "🌵",
     "................",
     "................",
     "......###.......",
     ".....#lLt#......",
     "...###lLt#......",
     "..#lt#lLt###....",
     "..#lt#lLt#lt#...",
     "..#lLllLt#lt#...",
     "...#ttlLtllt#...",
     "....##lLttt#....",
     "..####lLt###....",
     ".#JJJJlLtJJJ##..",
     ".#JJJJJJJJjjjj#.",
     ".#jjjjjjjjjjj#..",
     "..###########...",
     "................")

icon("themes", "cos.theme.arc_en_ciel", "Arc-en-ciel", "🌈",
     "................",
     "................",
     "................",
     "................",
     "................",
     "......####......",
     "....##EEEE##....",
     "...#EEaaaaEE#...",
     "..#EaayyyyaaE#..",
     ".#EEayllllyaEE#.",
     ".#EaylB##BlyaE#.",
     ".####B#..#B####.",
     ".#sss##..##sss#.",
     "..#s##....##s#..",
     "...#........#...",
     "................")

icon("themes", "cos.theme.nuit_etoilee", "Nuit étoilée", "✨",
     "................",
     "......####......",
     "....##dddd##....",
     "...#ddddddyd#...",
     "..#dwwddddddd#..",
     "..#dwwddddddd#..",
     ".#dwwyddddddwd#.",
     ".#dwyydddddddd#.",
     ".#dyyydddddhdd#.",
     ".#dyyyydddhyhd#.",
     "..#dyyaaaadhd#..",
     "..#ddaaaadddd#..",
     "...#dddddwdd#...",
     "....##dddd##....",
     "......####......",
     "................")

icon("themes", "cos.theme.aurore_boreale", "Aurore boréale", "🌌",
     "................",
     "...##########...",
     "..#dddddddddd#..",
     ".#ddwddddxxxld#.",
     ".#dddddxxlllLd#.",
     ".#ddxxxlLlLlLd#.",
     ".#dxlllLlLdLdd#.",
     ".#xlLlLdLddddd#.",
     ".#lLdLddddddwd#.",
     ".#ddddddddTddd#.",
     ".#dTddddTTTTdd#.",
     ".#TTTdTTTTTTTd#.",
     ".#TTTTTTTTTTTT#.",
     "..#TTTTTTTTTT#..",
     "...##########...",
     "................")

icon("themes", "cos.theme.royal", "Royal", "👑",
     "................",
     "...#............",
     "..#y##########..",
     "..#jyyyyyyyyyy#.",
     "..#jnMMMMMMMMV#.",
     "..#jnMyMyMyMV#..",
     "..#jnMyyyyyMV#..",
     "..#jnMyEyEyV#...",
     "..#jnMMMMMV#....",
     "..#jnMMMMV#.....",
     "..#jnMMV##......",
     "..#jnV##........",
     "..#j##..........",
     "..#j#...........",
     "...#............",
     "................")

icon("themes", "cos.theme.cerisiers", "Cerisiers", "🍒",
     "................",
     "......##.#......",
     ".....#ww#w#.....",
     "....##wIIw##....",
     "...#wCIIIICw#...",
     "..#wIICiiCIIw#..",
     ".#w#IiCiiCiI#w#.",
     ".#wIIiiyaiiIIw#.",
     "..#IICiayiCII#..",
     "...#CiiiiiiC#...",
     "..#wIIiiiiIIw#..",
     "..#wwIIIIIIww#..",
     "...##wwCCww##...",
     ".....######.....",
     "................",
     "................")

icon("themes", "cos.theme.plage", "Plage", "🏖️",
     "................",
     "......####......",
     "....##EEww##....",
     "...#EEEwwwEE#...",
     "..#EEEwwwEEEs#..",
     ".#EEEwwwEEEssc#.",
     ".#E##E##E##c#c#.",
     "..#..#.##..#.#..",
     ".......#........",
     "..####.#.#####..",
     ".#BBhB###BBDDd#.",
     ".#hJJwJJJJJjjD#.",
     ".#JJJJJJjjjjjU#.",
     "..############..",
     "................",
     "................")

icon("themes", "cos.theme.feuilles_mortes", "Feuilles mortes", "🍂",
     "................",
     ".......##.......",
     "......#ff#......",
     "....##fRfe##....",
     "...#f#fRee#e#...",
     "...#fffReeee#...",
     "..#ffReReeRoo#..",
     "...#feRReRoo#...",
     "..#fR#eReo#Ro#..",
     "...#e#eRoo#o#...",
     "....##eRoo##....",
     "......#RR#......",
     "......#R#.......",
     "......#R#.......",
     ".......#........",
     "................")

icon("themes", "cos.theme.flocons", "Flocons", "❄️",
     "................",
     ".....#..........",
     "...##x##...#....",
     "..#h#w#h#.#x#...",
     "..##hwh###xwx#..",
     ".#xwwwwwx##x#...",
     "..##hwh##..#....",
     "..#h#w#h#.......",
     "...##x##.#.#.#..",
     ".....#..#x#h#x#.",
     ".........#hwh#..",
     "........#hwwwh#.",
     ".........#hwh#..",
     "........#x#h#x#.",
     ".........#.#.#..",
     "................")

icon("themes", "cos.theme.champignonniere", "Champignonnière", "🍄",
     "................",
     "......####......",
     "....##AAoo##....",
     "...#AAAwooRR#...",
     "..#AAoooooowR#..",
     "..#AwooooooRR#..",
     "...#zzzzzzzz#...",
     "..#Ao##ws##AR#..",
     ".#AowR#ws#AowR#.",
     ".#zzzz#ws#zzzz#.",
     "..#ws##ws##ws#..",
     ".#lLlLlwslLlLl#.",
     ".#LLLLLLLLLLLt#.",
     "..#tttttttttt#..",
     "...##########...",
     "................")

icon("themes", "cos.theme.caverne_tresors", "Caverne aux trésors", "💎",
     "................",
     "................",
     ".....######.....",
     "...##gGGGGg##...",
     "..#gGsGGGGGgk#..",
     ".#gGGpppppGGgk#.",
     ".#GGpqqqqqqpgk#.",
     ".#Gspqqwqqqpgk#.",
     ".#Ggpqqqqqqpgk#.",
     ".#Ggpqqyqxqpgk#.",
     ".#GgpqyyaAqpgk#.",
     ".#GgyyaayaoAgk#.",
     ".#kkkkkkkkkkkk#.",
     "..############..",
     "................",
     "................")


icon("themes", "cos.theme.ciel", "Ciel", "🌤️",
     "................",
     "................",
     "........####....",
     ".......#yyyy#...",
     "......#yyyyaa#..",
     "...####yyyyaa#..",
     "..#wwww#yyaaa#..",
     ".#wwwwww#yaa#...",
     ".#wwwwwwwwwww#..",
     ".#wwwwwwwwwwws#.",
     ".#sswwwwwwwsss#.",
     "..#ssssssssss#..",
     "...##########...",
     "................",
     "................",
     "................")

icon("themes", "cos.theme.velours", "Velours", "🍷",
     "................",
     "................",
     ".##############.",
     ".#aayyyyyyyyaa#.",
     ".##############.",
     ".#rZZ#....#ZZr#.",
     ".#rZZ#....#ZZr#.",
     ".#rZZZ#..#ZZZr#.",
     ".#ayaa#..#aaya#.",
     ".#rZZ#....#ZZr#.",
     ".#rZZZ#..#ZZZr#.",
     ".#rZZZ#..#ZZZr#.",
     ".######..######.",
     "................",
     "................",
     "................")

# ---- Titres -------------------------------------------------------------------------------------

icon("titres", "cos.title.petit", "Le Petit", "🏷️",
     "................",
     ".......##.......",
     "......#II#......",
     "......#Ii#......",
     ".....#iIii#.....",
     "....#iiiiCC#....",
     "....#whhhhD#....",
     "....#whhhhD#....",
     "....#wwwwwG#....",
     "....#wwwwsG#....",
     "....#wwwwsG#....",
     "....#wwwwsG#....",
     "....#swwwss#....",
     ".....#ssss#.....",
     "......####......",
     "................")

icon("titres", "cos.title.gourmet", "Le Gourmet", "🏷️",
     "................",
     "................",
     ".......##.......",
     "......#ss#......",
     ".....##Gg##.....",
     "....#wwssss#....",
     "...#wwsssssG#...",
     "..#wwssssssGG#..",
     "..#wsssssssGG#..",
     ".#wsssssssGGGg#.",
     ".#ssssssssGGgg#.",
     ".##############.",
     "..#gGGGGGGGGg#..",
     "...##########...",
     "................",
     "................")

icon("titres", "cos.title.reveur", "Le Rêveur", "🏷️",
     "................",
     "........###.....",
     "...#...#yyy#....",
     "..#y#.#yya#.....",
     ".#yyy#yya#......",
     "..#y##yya#......",
     "...#.##yya##....",
     "....#wwsyyya#...",
     "...#wwwwswws##..",
     "..#wwwwwswwwss#.",
     ".#wwwwwwwwwsss#.",
     ".#swwwwwwwsssh#.",
     "..#sssssssshh#..",
     "...##########...",
     "................",
     "................")

icon("titres", "cos.title.curieux", "Le Curieux", "🏷️",
     "................",
     "................",
     "....######......",
     "...#aaaaaa#.....",
     "..#aawxxxaa#....",
     "..#awxxxhha#....",
     "..#axxxhhha#....",
     "..#axxhhhha#....",
     "..#axhhhhh##....",
     "..#aahhhh#U#....",
     "...#aaaa#UUU#...",
     "....######UUu#..",
     "..........#uuu#.",
     "...........#uu#.",
     "............##..",
     "................")

icon("titres", "cos.title.dormeur", "Le Dormeur", "🏷️",
     "................",
     "............##..",
     "...........#ws#.",
     "..........#E#s#.",
     ".........#ww##..",
     "........#wwE#...",
     ".......#wEEE#...",
     ".....##EEEww#...",
     "....#EEEwwwE#...",
     "...#EEwwwEEE#...",
     "..#EwwwEEEww#...",
     ".#w#########w#..",
     ".#sssssssssss#..",
     "..###########...",
     "................",
     "................")

icon("titres", "cos.title.mysterieux", "Le Mystérieux", "🏷️",
     "................",
     "................",
     "................",
     "...##########...",
     "..#CnnnnnnnnM#..",
     ".#CnMMMMMMMMMV#.",
     ".#nM##MMMM##MV#.",
     ".#nMMMMMMMMMVV#.",
     "..#MMMV##VMVV#..",
     "...#MV#..#VV#...",
     "....##....##....",
     "................",
     "................",
     "................",
     "................",
     "................")

icon("titres", "cos.title.farceur", "Le Farceur", "🏷️",
     "................",
     "..#..........#..",
     ".#y##......##y#.",
     ".#yEE#....#aay#.",
     "..#EEE#..#aaa#..",
     "..#EEEE##aaaa#..",
     "...#EEEEaaaa#...",
     "...#EEEEaaaa#...",
     "..#EEEEEaaaaa#..",
     "..#EEEEEaaaaa#..",
     ".#wwwwwwwwwwww#.",
     ".#ssssssssssss#.",
     "..############..",
     "................",
     "................",
     "................")

icon("titres", "cos.title.aventurier", "L'Aventurier", "🏷️",
     "................",
     "........##..##..",
     ".......#fE##Ec#.",
     "........#EEcc#..",
     ".......#eEEEEc#.",
     "......#eEwEEcc#.",
     "......#EEEEwcc#.",
     ".....#jEwEEcc#..",
     "....#jUcEcccc#..",
     "...#jU##ccc##...",
     "..#jU#..###.....",
     ".#jU#...........",
     ".#U#............",
     "..#.............",
     "................",
     "................")

icon("titres", "cos.title.champion", "Le Champion", "🏷️",
     "................",
     "....##....##....",
     "...#Bb#..#Ec#...",
     "...#BBb##EEc#...",
     "....#BBbEEc#....",
     ".....#BbEc#.....",
     "....##yyaa##....",
     "...#yyyyaaao#...",
     "..#yyyyyaaaoo#..",
     "..#yyyywaaaoo#..",
     "..#yyywwwaaoR#..",
     "..#aayywaaooR#..",
     "...#aaaaaooR#...",
     "....##ooRR##....",
     "......####......",
     "................")

icon("titres", "cos.title.sage", "Le Sage", "🏷️",
     "................",
     "...#........#...",
     "..#U#......#U#..",
     "..#UU######UU#..",
     "..#UjjjjjjjjU#..",
     "..#jwwjjjjwwj#..",
     ".#jwyywjjwyywj#.",
     ".#jwy#wjjwy#wj#.",
     ".#Ujwwjaajwwju#.",
     ".#UjjJJaaJJjju#.",
     ".#UUjJjJjJjuuu#.",
     "..#UUJjJjJjuu#..",
     "...#uuaaaauu#...",
     "....########....",
     "................",
     "................")

icon("titres", "cos.title.legendaire", "Le Légendaire", "🏷️",
     "................",
     "................",
     ".......##.......",
     "......#yy#......",
     "......#wy#......",
     "..#####yy#####..",
     ".#yyyyyyyyyyaa#.",
     "..#yyyyyyyyaa#..",
     "...#yyyyyyaa#...",
     "....#yyyyaa#....",
     "....#yyyaaa#....",
     "....#yyaaaa#....",
     "...#yy####aa#...",
     "...#y#....#a#...",
     "....#......#....",
     "................")

icon("titres", "cos.title.chercheur_tresors", "Le Chercheur de trésors", "🏷️",
     "................",
     ".....####.......",
     "....#UjjU#......",
     ".....#jU#.......",
     ".....#jU#.......",
     ".....#jU#.......",
     ".....#jU#.......",
     "....#sGGg#......",
     "....#sGGg#.#....",
     "....#sGgg##y#...",
     "...#JJsgJJyaa#..",
     "..#JjjjjjjyaaU#.",
     ".#jjjUUUUUUUUu#.",
     "..############..",
     "................",
     "................")

icon("titres", "cos.title.botaniste", "Le Botaniste", "🏷️",
     "................",
     "................",
     ".........####...",
     "...######llll#..",
     "..#lllLL#LLLL#..",
     "..#LLLL#L#LL#...",
     "...##L#LL###....",
     ".....##LL#......",
     "...####LL####...",
     "..#AAAA##AAAA#..",
     "...#aaaooooo#...",
     "...#aaaooooo#...",
     "...#aaaooooo#...",
     "....#aaoooo#....",
     ".....######.....",
     "................")


# ---- Accessoires -------------------------------------------------------------------------------

icon("accessoires", "cos.accessory.noeud", "un nœud", "🎀",
     "................",
     "................",
     "................",
     "..##.......##...",
     ".#IC#.....#Ci#..",
     ".#IiC#...#CiC#..",
     ".#IiiC###CiiC#..",
     ".#IiiiCIiCiiC#..",
     ".#IiiC#Cc#CiC#..",
     ".#IiC##CC##CC#..",
     ".#iC##CcCc##C#..",
     ".#C#.#Cc#Cc##...",
     "..#..#C#.#C#....",
     "......#...#.....",
     "................",
     "................")

icon("accessoires", "cos.accessory.echarpe", "une écharpe", "🧣",
     "................",
     "................",
     "...#########....",
     "..#EwEwEwEwE#...",
     ".#EwEwEwEwEwE#..",
     ".#wE########wE#.",
     ".#Ew########Ew#.",
     ".#wEwEwEwEwEwE#.",
     "..#EwEwEwEwEE#..",
     "...#######wE#...",
     ".........#Ew#...",
     ".........#wE#...",
     ".........#Ew#...",
     "........#s#s#...",
     ".........#.#....",
     "................")

icon("accessoires", "cos.accessory.fleur", "une fleur", "🌼",
     "................",
     "................",
     "......####......",
     "....##wwww##....",
     "...#sswwwsss#...",
     "...#sswwwsss#...",
     "..#wsssyysssw#..",
     "..#wwwyyaawww#..",
     "..#wwwyaaawww#..",
     "..#wwwsaasssw#..",
     "...#ssswwwss#...",
     "...#ssswwwss#...",
     "....##wwww##....",
     "......####......",
     "................",
     "................")

icon("accessoires", "cos.accessory.casquette", "une casquette", "🧢",
     "................",
     "................",
     "................",
     ".....##.........",
     "...##bb##.......",
     "..#hBBBBb#......",
     ".#hBBBbBBb#.....",
     ".#hBBbBBBbb#....",
     ".#BBBbBBBBbb##..",
     ".#BBbBBBBBbbhh#.",
     ".#bbbbbbbbhhBB#.",
     "..######DDDDDd#.",
     "........######..",
     "................",
     "................",
     "................")

icon("accessoires", "cos.accessory.ballon", "un ballon", "🎈",
     "................",
     "......####......",
     ".....#eeee#.....",
     "....#IeeeEE#....",
     "...#IIeeEEEE#...",
     "...#eeeEEEEc#...",
     "...#eeEEEEcc#...",
     "...#eEEEEccc#...",
     "...#EEEEcccc#...",
     "....#EEcccc#....",
     "....#Eccccc#....",
     ".....######.....",
     "......#s#.......",
     ".......#s#......",
     "........#.......",
     "................")

icon("accessoires", "cos.accessory.lunettes", "des lunettes de soleil", "🕶️",
     "................",
     "................",
     "................",
     "................",
     "..############..",
     ".#GGGGGGGGGGGg#.",
     ".#gwhPPggwhPPg#.",
     ".#ghPPpggPPPpg#.",
     "..#gPpg##gPpg#..",
     "...#gg#..#gg#...",
     "....##....##....",
     "................",
     "................",
     "................",
     "................",
     "................")

icon("accessoires", "cos.accessory.haut_de_forme", "un haut-de-forme", "🎩",
     "................",
     "....#######.....",
     "...#sgggggk#....",
     "...#Ggkkkkk#....",
     "...#Ggkkkkk#....",
     "...#Ggkkkkk#....",
     "...#Ggkkkkk#....",
     "...#fEEEEEc#....",
     "...#EEEEEcc#....",
     "..##Ggkkkkk##...",
     ".#sGGggkkkkkk#..",
     ".#gggkkkkkkkk#..",
     "..###########...",
     "................",
     "................",
     "................")

icon("accessoires", "cos.accessory.couronne", "une petite couronne", "👑",
     "................",
     "................",
     "................",
     "...#...#...#....",
     "..#y#.#y#.#y#...",
     "..#ay#yyy#ya#...",
     "..#ayyyyyyya#...",
     "..#ayyyByyya#...",
     "..#ayyyyyyao#...",
     "..#ooooooooo#...",
     "...#########....",
     "................",
     "................",
     "................",
     "................",
     "................")

icon("accessoires", "cos.accessory.tulipe", "une tulipe", "🌷",
     "................",
     "....#..#..#.....",
     "...#E##E##E#....",
     "...#EE#eE#EE#...",
     "...#eEEEEEEc#...",
     "...#eEEEEEEc#...",
     "...#eEEEEEcc#...",
     "....#EEEEcc#....",
     ".....#cccc#.....",
     "...#..#L##......",
     "..#l#.#L#.##....",
     "..#lL##L##tL#...",
     "...#LL#L#LL#....",
     "....#LLLLL#.....",
     ".....#####......",
     "................")

icon("accessoires", "cos.accessory.glace", "une glace", "🍦",
     "................",
     "................",
     "......####......",
     ".....#wIIi#.....",
     "....#wIIiii#....",
     "...#IIIiiiiC#...",
     "...#IIiiiiC##...",
     "...########j##..",
     "....#JJjJJj##...",
     "....#JjJJjJ#....",
     ".....#JJjJ#.....",
     "......#jJ#......",
     "......#JJ#......",
     ".......##.......",
     "................",
     "................")

icon("accessoires", "cos.accessory.moufles", "des moufles", "🧤",
     "................",
     "......#####.....",
     ".....#fEEEc#....",
     "....#fEEEEEc#...",
     "...##EEEEEEcc#..",
     "..#fEcEEEEEcc#..",
     ".#fEEcEEEEEcc#..",
     ".#fEEcEEEEEcr#..",
     "..#EcEEEEEccr#..",
     "...#cEEEEEccr#..",
     "....#EEEEccrr#..",
     "...#wswswswsG#..",
     "...#wswswsGsG#..",
     "...#sGsGsGgGg#..",
     "....#########...",
     "................")

icon("accessoires", "cos.accessory.plume_doree", "une plume d'or", "🪶",
     "................",
     "..........###...",
     ".........#yya#..",
     "........#yyaoa#.",
     ".......#yyaoaa#.",
     "......#yyaoaaa#.",
     ".....#yyaoaao#..",
     "....#yyaoaao#...",
     "...#yaaoaao#....",
     "...#aaoaoo#.....",
     "...#aoaoo#......",
     "..#ko####.......",
     ".#k##...........",
     "..##b#..........",
     "....#...........",
     "................")

icon("accessoires", "cos.accessory.collier_coquillages", "un collier de coquillages", "🐚",
     "................",
     "..#..........#..",
     "..#..........#..",
     "...#........#...",
     "...#........#...",
     "...##......##...",
     "..#wI#....#wI#..",
     "..#Ii######Ii#..",
     "...#C#wIIi#C#...",
     "....#wIiIiC#....",
     "....#IiIiCC#....",
     ".....#iCCn#.....",
     "......#nn#......",
     ".......##.......",
     "................",
     "................")


icon("accessoires", "cos.accessory.cafe", "une tasse de café", "☕",
     "................",
     "................",
     "................",
     "................",
     "..##########....",
     ".#wwwwwwwwww#...",
     ".#wuuuuuuuuw###.",
     ".#swwwwwwwws#w#.",
     ".#swwwwwwwws#w#.",
     ".#sswwwwwwss###.",
     "..#sswwwwss#....",
     ".############...",
     ".#ssssssssss#...",
     "..##########....",
     "................",
     "................")

icon("accessoires", "cos.accessory.lunettes_rondes", "des lunettes rondes", "👓",
     "................",
     "................",
     "................",
     "................",
     "...###....###...",
     "..#UUU#..#UUU#..",
     ".#UwhhU##UwhhU#.",
     ".#UhhhUUUUhhhU#.",
     ".#UhhhU##UhhhU#.",
     "..#UUU#..#UUU#..",
     "...###....###...",
     "................",
     "................",
     "................",
     "................",
     "................")

icon("accessoires", "cos.accessory.noeud_papillon", "un nœud papillon", "🎀",
     "................",
     "................",
     "................",
     "................",
     "................",
     ".###........###.",
     ".#hb##....##bD#.",
     ".#hbbb####bbbD#.",
     ".#hbbb#dd#bbbD#.",
     ".#hbbb####bbbD#.",
     ".#hb##....##bD#.",
     ".###........###.",
     "................",
     "................",
     "................",
     "................")

icon("accessoires", "cos.accessory.monocle", "un monocle", "🧐",
     "................",
     "................",
     "....######......",
     "...#yyyyyy#.....",
     "..#y######y#....",
     "..#y#hhhh#y#....",
     "..#y#hwhh#a#....",
     "..#a#hhhh#a#....",
     "..#a######a#....",
     "...#aaaaaaa#....",
     "....######a#....",
     ".........#k#....",
     ".........#a#....",
     "..........#.....",
     "................",
     "................")

icon("accessoires", "cos.accessory.canne", "une canne à pommeau", "🦯",
     "................",
     "......####......",
     ".....#yyaa#.....",
     ".....#yaaa#.....",
     "......#aa#......",
     "......#jU#......",
     "......#jU#......",
     "......#jU#......",
     "......#jU#......",
     "......#jU#......",
     "......#jU#......",
     "......#jU#......",
     "......#jU#......",
     "......#ss#......",
     "......####......",
     "................")

icon("accessoires", "cos.accessory.montre_gousset", "une montre à gousset", "🕰️",
     "................",
     "......####......",
     ".....#y##y#.....",
     "......#aa#......",
     "....###aa###....",
     "...#yyyyyyyy#...",
     "..#ywwwwwwwwa#..",
     "..#ywwwkwwwwa#..",
     "..#ywwwkkkwwa#..",
     "..#ywwwwwwwwa#..",
     "..#awwwwwwwwd#..",
     "...#aaaaaaaa#...",
     "....########....",
     "................",
     "................",
     "................")

# ---- Cadres -------------------------------------------------------------------------------------

icon("cadres", "cos.grave.bougies", "Bougies", "🕯️",
     "................",
     "....#...........",
     "...#y#..........",
     "..#yay#.....#...",
     "..#yay#....#y#..",
     "...#a#....#yay#.",
     "...#k##...#yay#.",
     "..#wwss#...#a#..",
     "..#wwss#...#k#..",
     "..#wwss#..#wss#.",
     "..#wwss#..#wss#.",
     "..#wwss#.##wss#.",
     ".#GGGGGG#GGGGG#.",
     "..######.#####..",
     "................",
     "................")

icon("cadres", "cos.grave.couronne_fleurs", "Couronne de fleurs", "💐",
     "................",
     ".......##.......",
     ".....##ll##.....",
     "....#lwllIL#....",
     "...#lllllLLL#...",
     "..#lll####LLL#..",
     "..#yl#....#Ly#..",
     ".#lll#....#ttt#.",
     ".#lll#....#ttt#.",
     "..#IL#....#tI#..",
     "..#LLL####ttt#..",
     "...#LLLttttt#...",
     "....#Lwttyt#....",
     ".....##tt##.....",
     ".......##.......",
     "................")

icon("cadres", "cos.grave.feuilles", "Feuilles", "🍂",
     "................",
     "................",
     "................",
     ".......##.......",
     "......#ya#......",
     "......#ya#......",
     "..#..#yyaa#..#..",
     ".#o###yyaa###A#.",
     ".#EEo#yyaa#AEE#.",
     ".#aEEo#ya#AEEa#.",
     ".#aaEE#ya#EEaa#.",
     "..#aaaE##Eooa#..",
     "...#aaa##ooo#...",
     "....########....",
     "................",
     "................")

icon("cadres", "cos.grave.galets", "Galets", "🪨",
     "................",
     "......####......",
     ".....#JJJj#.....",
     "....#wJJjjU#....",
     ".....#jjUU#.....",
     "....#######.....",
     "...#wssGGGg#....",
     "..#wsGGGGGgk#...",
     "...#gGGgggk#....",
     "...#########....",
     "..#hhhDDDDDd##..",
     ".#hhDDDDDDDddd#.",
     ".#DDDDDDDddddd#.",
     "..#dddddddddd#..",
     "...##########...",
     "................")

icon("cadres", "cos.grave.ble", "Blé", "🌾",
     "................",
     "...#...##...#...",
     "..#y#.#ya#.#a#..",
     "..#ay#yaya#ay#..",
     "..#yay#ya#aya#..",
     "..#aya#ay#yay#..",
     "...##y####a##...",
     "...#j#jJjJ#J#...",
     "....#JjJjJj#....",
     ".....#jJjJ#.....",
     ".....#UUUU#.....",
     ".....#jJjJ#.....",
     "....#JjJjJj#....",
     "...#jJjJjJjJ#...",
     "....########....",
     "................")

icon("cadres", "cos.grave.etoiles", "Étoiles", "⭐",
     "................",
     "................",
     ".....#..........",
     "....#y#.........",
     "..###yy###......",
     ".#yywyyyya#.....",
     "..#yyyyya#......",
     "...#yyya#.......",
     "...#yyaa#..#....",
     "..#yy##a###y##..",
     "...##..##yyaaa#.",
     ".........#aaa#..",
     ".........#aaa#..",
     "..........###...",
     "................",
     "................")

icon("cadres", "cos.grave.colombes", "Colombes", "🕊️",
     "................",
     "..........##....",
     ".........#ww#...",
     "........#wws#...",
     "...##..#wwss#...",
     "..#ww#.#wws#....",
     ".#akw##wwss##...",
     "..#wwwwwwwssw#..",
     "...#wwwwwwsssw#.",
     "....#sswwwsss#..",
     ".....#ssssss#...",
     "......######....",
     "................",
     "................",
     "................",
     "................")

icon("cadres", "cos.grave.papillons", "Papillons", "🦋",
     "................",
     "..##...##.......",
     ".#yy#.#yy#......",
     ".#yAy#yAy#......",
     ".#yAAUAAy#......",
     "..#yAUAy#.......",
     "..#yA#Ay#.......",
     "...#y#y##...##..",
     "....#.#yy#.#yy#.",
     "......#yAy#yAy#.",
     "......#yAAUAAy#.",
     ".......#yAUAy#..",
     ".......#yA#Ay#..",
     "........#y#y#...",
     ".........#.#....",
     "................")

icon("cadres", "cos.grave.clair_de_lune", "Clair de lune", "🌙",
     "................",
     "......##........",
     "....##ww#.......",
     "...#www#........",
     "..#www#.........",
     "..#www#.........",
     ".#wwww#.........",
     ".#wwwy#.........",
     ".#wwyyy#........",
     ".#wyyyy##.......",
     "..#yyyyaa####...",
     "..#yyyaaaaaaa#..",
     "...#yaaaaaaa#...",
     "....##aaaa##....",
     "......####......",
     "................")

icon("cadres", "cos.grave.lanternes", "Lanternes", "🏮",
     "................",
     "......####......",
     ".....#yaao#.....",
     "....########....",
     "...#fEcEEcEc#...",
     "..#fEcfEEEcEc#..",
     ".#ffEcfEEEcEcr#.",
     ".#fEEcEEEEcEcr#.",
     "..#EEcEEEEcEr#..",
     "...#cEcEEcEr#...",
     "....########....",
     ".....#yaao#.....",
     "......#yy#......",
     ".......##.......",
     "................",
     "................")

icon("cadres", "cos.grave.aura_doree", "Halo doré", "✨",
     "................",
     "................",
     "..........#.....",
     ".........#w#....",
     "....#...#wyw#...",
     "...#w#...#w#....",
     "..#wyw#...#.....",
     "...#w#######....",
     "...#yyyyyyaa##..",
     "..#yyw####aaao#.",
     ".#yya#....#aoo#.",
     "..#aao####ooR#..",
     "...#aaooooRR#...",
     "....########....",
     "................",
     "................")

icon("cadres", "cos.grave.cristaux", "Cristaux", "💎",
     "................",
     ".......##.......",
     "......#wx#......",
     ".....#wxBb#.....",
     "..##.#wxBb###...",
     ".#wI##wxBb#Cn#..",
     ".#Ii##xxBb#Cn#..",
     ".#Ii##xxBb#nV#..",
     ".#Ii##xBBb#nV#..",
     ".#iC##xBbb#nV#..",
     ".#iC##BBbb#VM#..",
     ".#CM##Bbbd#VM#..",
     ".#gGgGgGgGgGg#..",
     "..###########...",
     "................",
     "................")

icon("cadres", "cos.grave.cercle_fees", "Cercle de fées", "🍄",
     "................",
     ".......#........",
     "......#y#.......",
     ".....#ywy#......",
     "....###y####....",
     "...#EEE##EEE##..",
     "..#EwEEE#EwEEE#.",
     "..#cEEEc#cEEEc#.",
     "..###ww#.#ww##..",
     ".#EE#ww###wwEE#.",
     ".#lLllLLllLLlL#.",
     ".#LLLLLLLLLLLL#.",
     "..#tttttttttt#..",
     "...##########...",
     "................",
     "................")


icon("cadres", "cos.grave.paquerettes", "Pâquerettes", "🌼",
     "................",
     "........#.......",
     ".......#w#......",
     "...#..#wyw#.....",
     "..#w#..#w#..#...",
     ".#wyw#.#L#.#w#..",
     "..#w#..#L##wyw#.",
     "..#L#..#L#.#w#..",
     "..#L#..#L#.#L#..",
     ".##L####L###L##.",
     ".#lLllllLlllLl#.",
     ".#LLLLLLLLLLLL#.",
     "..############..",
     "................",
     "................",
     "................")

icon("cadres", "cos.grave.roses", "Roses rouges", "🌹",
     "................",
     "................",
     "......####......",
     ".....#EEEE#.....",
     "....#EERREE#....",
     "....#ERREERE#...",
     "....#RERRRER#...",
     ".....#RRRRR#....",
     "......##L##.....",
     "....####L#......",
     "...#lLLLL#......",
     "....####L#......",
     ".......#L#......",
     "........#.......",
     "................",
     "................")

# ---- Auras --------------------------------------------------------------------------------------
# What is drawn around the Plynling (tools/plynling-art/auras.py), as the thing itself: no Plynling.

icon("auras", "cos.aura.scintillements", "Scintillements", "✨",
     "................",
     "......#.....#...",
     ".....#w#...#w#..",
     ".....#y#..#wwy#.",
     "....#wya#..#y#..",
     "..##wyyya##.#...",
     ".#wyyyyyyaa#....",
     "..##yyyaa##.....",
     "....#yao#.......",
     ".....#a#...#....",
     ".....#o#..#y#...",
     "......#..#ywy#..",
     "..........#a#...",
     "...........#....",
     "................",
     "................")

icon("auras", "cos.aura.bulles", "Bulles", "🫧",
     "................",
     "............##..",
     "...........#wh#.",
     ".....#####.#hb#.",
     "...##xwwhh####..",
     "..#xwhhhhhhb#...",
     ".#xwhhhhhhhIb#..",
     ".#xhhhhhhhhIb#..",
     ".#xhhhhhhhhIb#..",
     ".#bhhhhhhhIIb#..",
     ".#bbhhhhhIIbb#..",
     "..#bbhhhIIbb#...",
     "...##bbbbb##.#..",
     ".....#####..#w#.",
     ".............#..",
     "................")

icon("auras", "cos.aura.petales", "Pétales", "🌸",
     "................",
     "................",
     "....###....##...",
     "...#IIi#..#Ii#..",
     "..#IIiii#..#C#..",
     "..#Iiiiic#..#...",
     "...#iiicc#......",
     "....#iCc#.......",
     ".....###..##....",
     ".........#Ii#...",
     "........#IIic#..",
     "..##....#iiCc#..",
     ".#Ii#....#Cc#...",
     "..#C#.....##....",
     "...#............",
     "................")

icon("auras", "cos.aura.flocons", "Flocons", "❄️",
     "................",
     ".............#..",
     "......#.#...#w#.",
     ".....#x#x#...#..",
     "....#.#w#.#.....",
     "...#h#hwh#h#....",
     "..#x#hhwhh#x#...",
     "...#wwwwwww#....",
     "..#x#hhwhh#x#...",
     "...#h#hwh#h#....",
     "....#.#w#.#.....",
     ".....#x#x#......",
     "..#...#.#....#..",
     ".#h#........#w#.",
     "..#..........#..",
     "................")

icon("auras", "cos.aura.feuilles", "Feuilles mortes", "🍁",
     "................",
     ".......#........",
     "......#f#.......",
     "...#.#fAf#.#....",
     "..#f##fRe##f#...",
     "..#fA#fRe#Ae#...",
     "..##ffeReefe#...",
     ".#fAffeReeeee#..",
     "..#ffffReeee#...",
     "...#efeReee#....",
     "....##eRe##..#..",
     "......#u#...#y#.",
     "......#u#..#ya#.",
     ".......#...#u#..",
     "............#...",
     "................")

icon("auras", "cos.aura.lucioles", "Lucioles d'été", "🌟",
     "................",
     ".....##.........",
     "....#kk#....#...",
     "...#hkkh#..#Y#..",
     "..#hskksh##YwY#.",
     "..#hhkkhh#.#Y#..",
     "...#YyyY#...#...",
     "..#YywwyY#......",
     "..#YywwyY#......",
     "...#YyyY#.......",
     "....#YY#....#...",
     ".....##....#Y#..",
     "...#......#YwY#.",
     "..#y#......#Y#..",
     "...#........#...",
     "................")


icon("auras", "cos.aura.mouches", "Mouches", "🪰",
     "................",
     "................",
     "................",
     "..####.##.####..",
     ".#ssws#EE#swss#.",
     ".#ssss####ssss#.",
     "..####kggk####..",
     ".....#kggk#.....",
     ".....#gGGg#.....",
     ".....#kggk#.....",
     "......#gg#......",
     ".......##.......",
     "................",
     "................",
     "................",
     "................")

icon("auras", "cos.aura.confettis", "Confettis", "🎊",
     "................",
     "...##...........",
     "..#EE#....#.....",
     "...##....#B#....",
     ".........#B#....",
     "..........#.....",
     ".....##.........",
     "....#yy#....#...",
     ".....##....#l#..",
     "...........#l#..",
     "..##........#...",
     ".#ii#...##......",
     "..##...#xx#.....",
     "........##......",
     "................",
     "................")

icon("auras", "cos.aura.eclairs", "Éclairs", "⚡",
     "................",
     ".......####.....",
     "......#yyy#.....",
     ".....#yyy#......",
     "....#yyy####....",
     "...#yyyyyya#....",
     "....####yya#....",
     ".......#yy#.....",
     "......#yy#......",
     ".....#yy#.......",
     "....#yy#........",
     "....#y#.........",
     ".....#..........",
     "................",
     "................",
     "................")

icon("auras", "cos.aura.etoiles_filantes", "Étoiles filantes", "🌠",
     "................",
     "................",
     "..........#.....",
     ".........#y#....",
     "........#yyy#...",
     ".......#yywyy#..",
     ".......##yyy#...",
     "......#w##y#....",
     ".....#h#..#.....",
     "....#h#.........",
     "...#D#..........",
     "..#D#...........",
     "...#............",
     "................",
     "................",
     "................")

# ---- Traits -------------------------------------------------------------------------------------
# A Plynling trait is a tile, as in CK3: a framed square whose rim and background say the kind
# (enfance gold on wine, personnalité bronze on teal, coping silver on slate), with the symbol on it.
# Tiles are 22×22 like the badges — one art pixel per screen pixel at Discord's 22 px — so the
# symbol gets up to 16×16. Only the symbol is drawn by hand; tile() composes the frame.

TRAIT_KINDS = {
    # kind: (rim lit, rim shaded, rim's inner line, background, background shaded)
    "childhood": ("y", "o", "a", "r", "z"),
    "personality": ("J", "U", "j", "t", "T"),
    "coping": ("s", "g", "G", "P", "p"),
}


def outlined(*fill):
    """A symbol's fill wrapped in the 1-pixel outline: every empty cell touching the fill becomes
    "#". Holes of one or two cells come out dark, like a shadow. "+" is a thin line — a handle, a
    leg, a cord: an outline-coloured pixel that gets no outline of its own."""
    w = max(len(r) for r in fill) + 2
    rows = ["." * w] + ["." + r.ljust(w - 2, ".") + "." for r in fill] + ["." * w]
    def filled(x, y):
        return 0 <= y < len(rows) and 0 <= x < w and rows[y][x] not in ".+"
    return ["".join("#" if c == "+" or c == "." and any(filled(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                    else c for x, c in enumerate(r)) for y, r in enumerate(rows)]


def tile_frame(kind):
    """The bare tile of a trait kind, as rows of characters (lint.py lints it once, apart from the
    symbols)."""
    lit, shade, inner, bg, bg_shade = TRAIT_KINDS[kind]
    grid = []
    for y in range(22):
        row = []
        for x in range(22):
            if not (1 <= x <= 20 and 1 <= y <= 20) or (x in (1, 20) and y in (1, 20)):
                row.append(".")
            elif x in (1, 20) or y in (1, 20) or (x in (2, 19) and y in (2, 19)):
                row.append("#")
            elif x in (2, 19) or y in (2, 19):
                row.append(lit if x == 2 or y == 2 else shade)
            elif x in (3, 18) or y in (3, 18):
                row.append(inner)
            else:
                row.append(bg if x + y <= 21 else bg_shade)
        grid.append(row)
    return ["".join(r) for r in grid]


def tile(kind, *symbol, at=None, glints=()):
    """A 22×22 trait tile: a 1-pixel outline with cut corners, a two-pixel rim, a two-tone
    background, and the symbol ("." where the background shows, at most 16×16) centred on it — or
    with its top left at `at`. The symbol may cover the rim's inner line, nothing further out.
    glints are (x, y, char), set last."""
    rows = [r for r in symbol if r.strip(".")]
    left = min(len(r) - len(r.lstrip(".")) for r in rows)
    width = max(len(r.rstrip(".")) for r in rows) - left
    rows = [r[left:left + width].ljust(width, ".") for r in rows]
    ox, oy = at or ((22 - width) // 2, (22 - len(rows)) // 2)
    grid = [list(r) for r in tile_frame(kind)]
    for sy, r in enumerate(rows):
        for sx, c in enumerate(r):
            if c == ".":
                continue
            x, y = ox + sx, oy + sy
            assert 3 <= x <= 18 and 3 <= y <= 18, f"the symbol leaves the tile's face at ({x},{y})"
            grid[y][x] = c
    for x, y, c in glints:
        grid[y][x] = c
    return ["".join(r) for r in grid]


# The symbols, by trait key: a fill, outlined at use.
TRAIT_SYMBOLS = {
    # Autoritaire: a red megaphone.
    "bossy": (
        "...........fw",
        ".........fEEw",
        ".......fEEEEw",
        ".....fEEEEEEw",
        "GGGfEEEEEEEEs",
        "gGGcEEEEEEEEs",
        ".....cEEEEEcs",
        "...UU..ccEEcs",
        "...UU....cccs",
        "...........cG"),
    # Adorable: pleading eyes.
    "charming": (
        "....wyyyy....",
        "..wyyyyyyyA..",
        ".wyyyyyyyyyA.",
        ".yy##yyy##yA.",
        "yyyyyyyyyyyAA",
        "yywddyyywddAA",
        "yyddwyyyddwAa",
        "yIdhdyyydhdIa",
        "yIIyyy#yyyIIa",
        ".yyyy#y#yyAa.",
        "..AAyyyyyAa..",
        "....aaaaa...."),
    # Curieux: a magnifying glass.
    "curious": (
        "..sssss......",
        ".sxwxhhG.....",
        "sxwxhhhbG....",
        "sxxhhhhbG....",
        "sxhhhhbbG....",
        "shhhhbbdG....",
        "GhhhbbddG....",
        ".GbbbddGGj...",
        "..GGGGGjjU...",
        "........jjU..",
        ".........jjU.",
        "..........jU."),
    # Rêveur: a cloud and a star.
    "pensive": (
        ".y............",
        "yyy...........",
        ".y....wwss....",
        "...wwwwwwsss..",
        "..wwwwwwwssss.",
        ".wwwwwwwsssssG",
        "wwwwwwssssssGG",
        "wssssssssGGGGg",
        ".sGGGGGGGGGgg."),
    # Turbulent: a tornado.
    "rowdy": (
        "wwwwsssssssG.",
        "GGGGGGggggg..",
        ".wwwssssssG..",
        "..GGGGgggg...",
        "..wwsssssG...",
        "...GGGggg....",
        "....wssG.....",
        "....GGgg.....",
        ".....wsG.....",
        ".....Gg......",
        "......s......",
        "......g......"),
    # Courageux: a lion's face in its mane.
    "brave": (
        "...oRooRo...",
        ".oRoooooRoo.",
        "oRoyyyyyyoRo",
        "Royyyyyyyyao",
        "oyy#yyyy#yao",
        "Ryyyyyyyyyao",
        "oyyyy##yyyaR",
        "Roy#yyyy#aoR",
        "oRoyy##yaoRo",
        ".oRoaaaaoRo.",
        "..oRoooRoo..",
        "....RoR....."),
    # Peureux: a startled rabbit.
    "craven": (
        ".wIs...wIs.",
        ".wIs...wIs.",
        ".wIs...wIs.",
        ".wws...wws.",
        "wwwwwwwwwss",
        "ww#wwww#wss",
        "wiwwwwwwiss",
        "wwwwIIwwwss",
        ".wwwwwwwss.",
        "..sssssss.."),
    # Calme: a leaf.
    "calm": (
        ".........llY",
        ".......lllYL",
        ".....llllYLL",
        "....llllYLLL",
        "...llllYLLL.",
        "..llllYLLL..",
        "..lllYLLL...",
        ".lllYLLL....",
        ".llYLL......",
        ".lYLL.......",
        "lYL.........",
        "Y..........."),
    # Colérique: a flame.
    "wrathful": (
        "....E......",
        "....EE.....",
        "...EfE..E..",
        "...EffE.EE.",
        "..EEffEEEE.",
        ".EEfyffEfEc",
        ".EfyyfffEEc",
        "EEfyywyffEc",
        "EfyywwyyfEc",
        "Efyywwwyfcc",
        "cEfyyyyyfc.",
        ".ccfffffcc.",
        "..ccccccc.."),
    # Pudique: a white lily.
    "chaste": (
        ".....ws.....",
        "w....ws....s",
        "ww...ws...ss",
        "www..ws..sss",
        "wwww.ws.ssss",
        ".wwwwyyssss.",
        "..wwwyysss..",
        "...wwssss...",
        ".....LL.....",
        ".ll..L..LL..",
        "..llLLLLL...",
        ".....L......"),
    # Fleur bleue: a heart and its arrow.
    "lustful": (
        "..........sw.",
        "..iii...iJss.",
        ".iIIii.iJiCC.",
        ".iIiiiiJiiCC.",
        ".iiiiiJiiCCc.",
        "..iiiJiiCCc..",
        "...iJiiCCc...",
        "...JiiCCc....",
        "..J..iCc.....",
        "EJ....c......",
        "EE..........."),
    # Content: a cup of tea, still steaming.
    "content": (
        "...w..w.....",
        "..w..w......",
        "...w..w.....",
        "wjJJJJJJjs..",
        "wwwwwwwwwsss",
        "wwwwwwwwss.s",
        "swwwwwwsssG.",
        ".swwwwssGG..",
        "sssssssssGG.",
        ".GGGGGGGGG.."),
    # Ambitieux: a trophy.
    "ambitious": (
        "..ywyyyyya..",
        "yyywyyyyyaaa",
        "y.ywyyyyya.a",
        "y.ywyyyyya.a",
        "yyywyyyyaaaa",
        "..yyyyyyaa..",
        "...yyyyaa...",
        "....yaa.....",
        "....yaa.....",
        "...yyaaa....",
        "..UUUUUUu...",
        "..uuuuuuu..."),
    # Travailleur: a wicker basket with its handle, fruit on top.
    "diligent": (
        "....jJJj....",
        "...j....j...",
        "..j.fE.l.j..",
        "..jfEEELLj..",
        "UUUUUUUUUUUU",
        "JjJJjJJjJJju",
        ".jjJjjJjjJu.",
        ".JjJJjJJjJu.",
        ".jjJjjJjjuu.",
        "..uuuuuuuu.."),
    # Paresseux: a bed, and a Z.
    "lazy": (
        ".........wwww",
        "...........w.",
        "U.........w..",
        "Uwws.....wwww",
        "UwssyhhhhhhB.",
        "UhhhhhhhhhhBD",
        "UBBBBBBBBBBDD",
        "UUUUUUUUUUUUu",
        "u...........u"),
    # Têtu: a cross rock.
    "stubborn": (
        "....wsssG....",
        "..wssssssGG..",
        ".wssssssGGGg.",
        "ss##ssGG##ggk",
        "sGG#GGGG#Gggk",
        "sGGGGGGGGgggk",
        "GGGGG###Ggggk",
        ".GGGgggggggk.",
        "..ggggggkkk.."),
    # Lunatique: a half moon.
    "fickle": (
        "....wyPP....",
        "..wyyyPPPp..",
        ".wyyyyPPPpp.",
        ".yyyyyPPPpp.",
        "yyyyyyPPPppp",
        "yyyyyyPPPppp",
        "yyyyyyPPpppp",
        "ayyyyyPPpppp",
        ".ayyyyPPppp.",
        ".aayyyPpppp.",
        "..aaayPppp..",
        "....aaPp...."),
    # Indulgent: a dove and its olive branch.
    "forgiving": (
        "......wws....",
        ".....wwss....",
        "....wwwss....",
        "..wwwwwss....",
        ".wkwwwwwsss..",
        "awwwwwwwwssss",
        "lLwwwwwwwwss.",
        ".lL..wwwss...",
        ".........ss.."),
    # Rancunier: a list of grudges, and the pencil.
    "vengeful": (
        "...........II",
        "...........Ec",
        "wwwwwwwws.Ec.",
        "wGGGGGwwsEc..",
        "wwwwwwwwEc...",
        "wEEEEGwEc....",
        "wwwwwwEcs....",
        "wGGGGJwws....",
        "wwwwkwwws....",
        "wEEEwwwws....",
        "wwwwwwwws....",
        "sssssssss...."),
    # Généreux: a gift.
    "generous": (
        "..yyA..yyA..",
        "..y.yAya.a..",
        "...yyyAaa...",
        "fEEEEyAEEEEc",
        "EEEEEyAEEEcc",
        "cccccyAccccr",
        ".EEEEyAEEEc.",
        ".EEEEyAEEEc.",
        ".EEEEyAEEcc.",
        ".EEEEyAEccc.",
        ".ccccyaccrr."),
    # Radin: a money bag tied at the neck, and its coin.
    "greedy": (
        "...j.Jj.....",
        "....JjU.....",
        "....####....",
        "...jJJjU....",
        "..JwJJjjU...",
        ".JJJJJjjUU..",
        "JJJJJjjjjUu.",
        "JJJJjjjjUyya",
        "JjjjjjjUyyao",
        ".jjjjUUUyaao",
        "..uuuuu.aoo."),
    # Sociable: two speech bubbles.
    "gregarious": (
        ".wwwwwws.....",
        "wwkwkwkss....",
        "wwwwwwsss....",
        ".wss.hhhhhhB.",
        ".s..hhkhkhkBB",
        "....hhhhhhhBB",
        ".....BBBBBhB.",
        ".........hB..",
        "..........B.."),
    # Timide: a blushing face peeking out from behind a curtain.
    "shy": (
        "EfEc........",
        "EfEc..yyyy..",
        "EfEc.yyyyyA.",
        "EfEcyyyyyyyA",
        "EfEcy#yy#yyA",
        "EfEcy#yy#yyA",
        "EfEcIyyyyIAA",
        "EfEcyyyyyyAa",
        "EfEc.yy##yA.",
        "EfEc..AAAa..",
        "EfEc........",
        "cccc........"),
    # Franc: a raised open hand.
    "honest": (
        "...Aa.Aa.....",
        "...Aa.Aa.Aa..",
        "Aa.Aa.Aa.Aa..",
        "Aa.Aa.Aa.Aa..",
        "Aa.Aa.Aa.Aa..",
        "AAAAAAAAAAaAa",
        "AAAAAAAAAAAa.",
        "AAAAAAAAAAa..",
        ".AAAAAAAAa...",
        "..aAAAAAa....",
        "...aaaaa.....",
        "...aaaaa....."),
    # Menteur: a masquerade mask on its stick.
    "deceitful": (
        "Ci........Cc",
        "CiiCC..CCCcc",
        "Ci###CC###cc",
        "Ci###Cc###cc",
        ".CiCc...Ccc.",
        ".........J..",
        "........J...",
        "........J...",
        ".......J....",
        ".......J...."),
    # Modeste: a seedling.
    "humble": (
        "Yll....lLL..",
        "llll..lLLLt.",
        ".llll.LLLt..",
        "..lllLLtt...",
        ".....L......",
        ".....L......",
        ".....L......",
        "..uUUUUUu...",
        ".uUUjUUUUu..",
        "uUUUUUUUUUu."),
    # Vaniteux: a hand mirror.
    "arrogant": (
        "...yyyyy....",
        "..yxwhhhy...",
        ".yxwhhhhby..",
        ".yxhhhhbby..",
        ".yhhhhbbby..",
        ".yhhhbbbdy..",
        ".yhhbbbddy..",
        "..ybbbddya..",
        "...yyyyaa...",
        ".....ya.....",
        ".....ya.....",
        "....yyaa...."),
    # Juste: a pair of scales.
    "just": (
        ".....yy.....",
        "yyyyyyyyyyya",
        ".s...ya...s.",
        "s.s..ya..s.s",
        "yyya.ya.yyya",
        ".aa..ya..aa.",
        ".....ya.....",
        ".....ya.....",
        "...yyyaaa...",
        "..aaaaaaao.."),
    # Capricieux: a die.
    "arbitrary": (
        ".wwwwwwwwws.",
        "wwwwwwwwwwss",
        "wwkkwwwwkkss",
        "wwkkwwwwkkss",
        "wwwwwwwwwwss",
        "wwwwwkkwwwss",
        "wwwwwkkwwwss",
        "wwwwwwwwwwss",
        "wwkkwwwwkkss",
        "wwkkwwwwkkss",
        "wwwwwwwwwsGG",
        ".sssssssGGG."),
    # Patient: an hourglass.
    "patient": (
        "uUUUUUUUUu",
        ".hwhhhhhh.",
        ".hyyyyyyh.",
        "..hyyyyh..",
        "...hyyh...",
        "....yh....",
        "...hhyh...",
        "..hhhyhh..",
        ".hhyyyyyh.",
        ".hyyyyyyh.",
        "uUUUUUUUUu"),
    # Impatient: a red alarm clock.
    "impatient": (
        "..Ec....Ec..",
        ".EEEEEEEEEc.",
        "EEwwwwkwwwcr",
        "EEwwwwkwwwcr",
        "EEwwwwkwwscr",
        "EEwwwwkkkwcr",
        "EEwwwwwwwscr",
        "EEwwwwwwsscr",
        ".Ecsssssscr.",
        "..rcccccrr..",
        "..k......k.."),
    # Frugal: a plain bowl of soup, a spoon in it.
    "temperate": (
        "........ss..",
        ".......ss...",
        "..wwwwsGww..",
        ".waaaaGAaaw.",
        "wsfaAaaaaoGs",
        "wwsssssssssG",
        ".wBBBBBBBBG.",
        ".swwwwwwssG.",
        "..ssssssGG..",
        "....GGGG...."),
    # Gourmand: an overflowing honey pot.
    "gluttonous": (
        "...jJJJJj...",
        "..uuuuuuuu..",
        "..yyyyyyya..",
        ".oyyoyyyyaR.",
        "oooyooyoaoRR",
        "ooooyooooRRR",
        "ooooooooRRRR",
        "ofooooooRRRR",
        ".ooooooRRRR.",
        "..ooooRRRR..",
        "...RRRRRR..."),
    # Confiant: an open padlock.
    "trusting": (
        ".ssss.......",
        "sGGGGs......",
        "sG..Gs......",
        "sG..Gs......",
        "....Gs......",
        "..yyyyyyyya.",
        "..ywyyyyyaa.",
        "..yyyy#yyaa.",
        "..yyy###yaa.",
        "..yyyy#yyaa.",
        "..yyyyyyaaa.",
        "..aaaaaaaao."),
    # Méfiant: two eyes looking aside.
    "paranoid": (
        ".wws....wws.",
        "wwwbs..wwwbs",
        "wwbk#..wwbk#",
        "wwbk#..wwbk#",
        "wwwbs..wwwbs",
        ".sss....sss."),
    # Superstitieux: a four-leaf clover.
    "zealous": (
        "...ll#ll.....",
        "..lll#lll....",
        ".llll#llLL...",
        "lllll#lLLLL..",
        "lllll#LLLLL..",
        "#####Y#####..",
        "llllL#LLLLL..",
        "lllLL#LLLLL..",
        ".lLLL#LLLL...",
        "..LLL#LLL....",
        "...LL#LL.....",
        ".........Lt..",
        "..........L.."),
    # Sceptique: one raised eyebrow.
    "cynical": (
        "....wyyy....",
        "..wyyyyyyy..",
        ".wy##yyyyyA.",
        ".yyyyyy##yA.",
        "yyy#yyyy#yAA",
        "yyy#yyyyyyAA",
        "yyyyyyyyyyAa",
        "yyyy####yyAa",
        ".yAyyyyyyAa.",
        "..AAAAAAaa..",
        "....aaaa...."),
    # Bienveillant: a heart held in two hands.
    "compassionate": (
        "..iii.iii...",
        ".iwiiiiiiC..",
        ".iiiiiiiCC..",
        "..iiiiiCC...",
        "J..iiiCC...J",
        "JJ..iCC...JJ",
        "JJJ..C...JJj",
        "JJJJJJJJJJjj",
        ".jJJJJJJJjj.",
        "..jjjjjjjj.."),
    # Froid: an ice cube in three-quarter view — pale top, lit left face, shaded right.
    "callous": (
        ".....wx.....",
        "...wwxxxx...",
        ".wwwxxxxxxx.",
        "xwwxxxxxxxxB",
        "xwxxxxxxxxBB",
        "xwxxxxxxBBBB",
        "xwxxxhBBBBBB",
        "xxxxxhbbbbbb",
        "BBBBBhbbbbbb",
        ".BBBBhbbbbb.",
        "...BBhbbb...",
        ".....hb....."),
    # Moqueur: a jester's cap.
    "sadistic": (
        "......yy......",
        "......Eb......",
        "y....EEbb....y",
        "EE..EEEbbb..bb",
        ".EE.EEEbbb.bb.",
        ".EEEEEEbbbbbb.",
        "..EEEEEbbbbb..",
        "..EcEEEbbbDb..",
        ".wwwwwwwwwwws.",
        ".syssyssysyss.",
        "..GGGGGGGGGG.."),
    # Excentrique: a top hat with a feather.
    "eccentric": (
        "..CMMMMMMV.I",
        "..CMMMMMMVIi",
        "..CMMMMMMIi.",
        "..CMMMMMMi..",
        "..lLlYLlLl..",
        "..nMMMMMMV..",
        "CnnnnMMMMMMV",
        ".VVVVVVVVVV."),
    # Mange ses émotions: a bitten cookie.
    "comfort_eater": (
        "....JJJ.....",
        "..JJJuJJ....",
        ".JJJJJJJj...",
        ".JuJJJJJJj..",
        "JJJJJuJJJjj.",
        "JJJJJJJJujjj",
        "JJuJJJJjjjuj",
        "JJJJJJjjjjjj",
        ".JJJujjjjuj.",
        ".jjjjjjjjjj.",
        "..jjjujjjj..",
        "....jjjj...."),
    # Sans appétit: an empty spoon.
    "inappetetic": (
        ".sss........",
        "swwss.......",
        "swwss.......",
        "swsss.......",
        "sssss.......",
        ".sGG........",
        "....sG......",
        ".....sG.....",
        "......sG....",
        ".......sG...",
        "........sG..",
        ".........sG.",
        "..........sG"),
    # Repentant: a candle.
    "contrite": (
        "....y....",
        "....yy...",
        "...yffy..",
        "...fEEf..",
        "....fE...",
        "....k....",
        "...wwss..",
        "...wwss..",
        "...wwss..",
        "...wsss..",
        "...wsss..",
        ".sGGGGGGg",
        "..gggggg."),
    # Imprévoyant: a banknote flying off on wings.
    "improvident": (
        "ww........ss",
        "www......sss",
        ".wwwlllllss.",
        "..wlYlllLLs.",
        "..lllttlLLt.",
        "..llLttLLLt.",
        "..lLLLLLLtt.",
        "...tttttt..."),
    # Reclus: a closed door.
    "reclusive": (
        "..UUUUUU..",
        ".UjJJJJjU.",
        "UjJwwwsjjU",
        "UjJwssGjjU",
        "UjJJJJJjjU",
        "UjJjJjJjjU",
        "UjJjJjJyjU",
        "UjJjJjJjjU",
        "UjJjJjJjjU",
        "UjJjJjJjjU",
        "GGGGGGGGGG",
        "gggggggggg"),
    # Irritable: a storm cloud.
    "irritable": (
        "....sGGG....",
        "..ssGGGGGg..",
        ".sGGGGGGGgg.",
        "sGGGGGGGgggg",
        "GGGGgggggggk",
        ".gggggyykkk.",
        "....yya.....",
        "...yya......",
        "..yyyyya....",
        "....yya.....",
        "....ya......",
        "...ya......."),
    # Dépensier: two shopping bags, their handles thin lines.
    "profligate": (
        ".......+++..",
        "......+...+.",
        "..+++.+...+.",
        ".+...+iiiiiC",
        ".+...+iiiiiC",
        "BBBBBBBiiiCC",
        "BhBBBBbiiiCC",
        "BhBBBBbiiCCC",
        "BBBBBBbiCCCC",
        "BBBBBbbCCCCn",
        "BBBBbbbnnnn.",
        "bbbbbbb....."),
    # Confident: a speech bubble with a heart.
    "confider": (
        ".wwwwwwwwws.",
        "wwwwwwwwwwss",
        "wwwiiwiiwwss",
        "wwwiiiiiwwss",
        "wwwwiiiwwsss",
        "wwwwwiwwssss",
        ".wwwsssssss.",
        ".ws.........",
        ".s.........."),
    # Écrit son journal: a notebook and its ribbon.
    "journaller": (
        ".LLLLLLLLLl",
        "sLlLLLLLLLl",
        ".LLwwwwwwLl",
        "sLLwGGGGwLl",
        ".LLwwwwwwLl",
        "sLLLLLLLLLl",
        ".LLLLLLLLLl",
        "sLLLLLLLLtl",
        ".LLLLLLLLtl",
        "sLLLLLLLttl",
        ".tttttttttt",
        ".......E...",
        ".......E..."),
    # Sportif: a running shoe.
    "athletic": (
        "EE..........",
        "EEE.........",
        "EwEE........",
        "EEwEEE......",
        "EEEwEEEE....",
        "EEEEwEEEEE..",
        "EEEEEEEEEEEc",
        "EEEEEEEEEEcc",
        "wwwwwwwwwwww",
        ".GGGGGGGGGG."),
}


# Every trait, by batch: key, name and emoji (the last two only for the sheet; the bot's catalog
# is the truth for both).
TRAITS = {
    ("traits_enfance", "childhood"): (
        ("bossy", "Autoritaire", "📣"),
        ("charming", "Adorable", "🥺"),
        ("curious", "Curieux", "🔍"),
        ("pensive", "Rêveur", "☁️"),
        ("rowdy", "Turbulent", "🌪️"),
    ),
    ("traits_perso_1", "personality"): (
        ("brave", "Courageux", "🦁"),
        ("craven", "Peureux", "🫣"),
        ("calm", "Calme", "🍃"),
        ("wrathful", "Colérique", "💢"),
        ("chaste", "Pudique", "🙈"),
        ("lustful", "Fleur bleue", "💘"),
        ("content", "Content", "😌"),
        ("ambitious", "Ambitieux", "🏆"),
        ("diligent", "Travailleur", "🧺"),
        ("lazy", "Paresseux", "🛌"),
        ("stubborn", "Têtu", "🪨"),
        ("fickle", "Lunatique", "🌗"),
    ),
    ("traits_perso_2", "personality"): (
        ("forgiving", "Indulgent", "🤲"),
        ("vengeful", "Rancunier", "📝"),
        ("generous", "Généreux", "🎁"),
        ("greedy", "Radin", "🪙"),
        ("gregarious", "Sociable", "🗣️"),
        ("shy", "Timide", "🫥"),
        ("honest", "Franc", "🫡"),
        ("deceitful", "Menteur", "🤥"),
        ("humble", "Modeste", "🌱"),
        ("arrogant", "Vaniteux", "🪞"),
        ("just", "Juste", "⚖️"),
        ("arbitrary", "Capricieux", "🎲"),
    ),
    ("traits_perso_3", "personality"): (
        ("patient", "Patient", "⏳"),
        ("impatient", "Impatient", "⏰"),
        ("temperate", "Frugal", "🥣"),
        ("gluttonous", "Gourmand", "🍯"),
        ("trusting", "Confiant", "🤝"),
        ("paranoid", "Méfiant", "👀"),
        ("zealous", "Superstitieux", "🍀"),
        ("cynical", "Sceptique", "🤨"),
        ("compassionate", "Bienveillant", "💗"),
        ("callous", "Froid", "🧊"),
        ("sadistic", "Moqueur", "😏"),
        ("eccentric", "Excentrique", "🎩"),
    ),
    ("traits_coping", "coping"): (
        ("comfort_eater", "Mange ses émotions", "🍪"),
        ("inappetetic", "Sans appétit", "🥄"),
        ("contrite", "Repentant", "🙏"),
        ("improvident", "Imprévoyant", "💸"),
        ("reclusive", "Reclus", "🐚"),
        ("irritable", "Irritable", "🌩️"),
        ("profligate", "Dépensier", "🛍️"),
        ("confider", "Confident", "🫂"),
        ("journaller", "Écrit son journal", "📔"),
        ("athletic", "Sportif", "🏃"),
    ),
}

for (group, kind), traits in TRAITS.items():
    for trait_key, name, emoji in traits:
        icon(group, f"trait.{trait_key}", name, emoji, *tile(kind, *outlined(*TRAIT_SYMBOLS[trait_key])))


# ---- Badges -------------------------------------------------------------------------------------
# A badge is a heater shield on a 22×22 canvas (one art pixel per screen pixel at Discord's 22 px):
# the outline, a two-pixel rim lit from the top left, and a two-tone field, whose colours say the
# tier (or moment / secret), with the subject on it. As with the trait tiles, only the subject is
# drawn by hand; shield() composes the rest. The tier also shows in the glints on the rim — one
# more per tier — rather than in extra borders. A 16×16 icon (a set's) fits as the subject as is.

# "L" lit rim, "S" shaded rim, "M" the rim's inner line, "f" field.
SHIELD = (
    "......................",
    "..##################..",
    ".#LLLLLLLLLLLLLLLLLL#.",
    ".#LMMMMMMMMMMMMMMMMS#.",
    ".#LMffffffffffffffMS#.",
    ".#LMffffffffffffffMS#.",
    ".#LMffffffffffffffMS#.",
    ".#LMffffffffffffffMS#.",
    ".#LMffffffffffffffMS#.",
    ".#LMffffffffffffffMS#.",
    ".#LMffffffffffffffMS#.",
    ".#LMffffffffffffffMS#.",
    ".#LMffffffffffffffMS#.",
    ".#LMffffffffffffffMS#.",
    ".#LMffffffffffffffMS#.",
    "..#LMffffffffffffMS#..",
    "...#LMffffffffffMS#...",
    "....#LMffffffffMS#....",
    ".....#LMMMMMMMMS#.....",
    "......##LLLSSS##......",
    "........######........",
    "......................",
)

# Where the glints go on the rim, in the order the tiers gain them.
SHIELD_GLINTS = ((5, 2), (2, 5), (11, 2), (2, 10))

SHIELD_TIERS = {
    # tier: (rim lit, rim shaded, rim's inner line, field, field shaded, glint colour, glint count)
    "bronze": ("J", "u", "j", "U", "u", "a", 0),
    "silver": ("s", "k", "G", "g", "k", "w", 1),
    "gold": ("y", "o", "A", "a", "o", "w", 2),
    "platinum": ("w", "G", "s", "h", "D", "x", 3),
    "diamond": ("x", "D", "B", "b", "d", "w", 4),
    "moment": ("I", "r", "i", "C", "c", "w", 2),
    "secret": ("b", "p", "P", "p", "q", "x", 1),
}


def shield_frame(tier):
    """The bare SHIELD in a tier's colours, glints included, as rows of characters."""
    lit, shade, inner, field, field_shade, glint, count = SHIELD_TIERS[tier]
    grid = [[{"L": lit, "S": shade, "M": inner, "f": field if x + y <= 21 else field_shade}.get(c, c)
             for x, c in enumerate(r)] for y, r in enumerate(SHIELD)]
    for x, y in SHIELD_GLINTS[:count]:
        grid[y][x] = glint
    return ["".join(r) for r in grid]


def shield(tier, *subject, at=None, glints=()):
    """A 22×22 badge: the SHIELD in the tier's colours and the subject ("." where the shield shows,
    at most 16×16) centred on it — or with its top left at `at`. The subject may cover the field
    and the rim's inner line, nothing further out. glints are (x, y, char), set last."""
    rows = [r for r in subject if r.strip(".")]
    left = min(len(r) - len(r.lstrip(".")) for r in rows)
    width = max(len(r.rstrip(".")) for r in rows) - left
    rows = [r[left:left + width].ljust(width, ".") for r in rows]
    ox, oy = at or ((22 - width) // 2, 3 + (15 - len(rows)) // 2)
    grid = [list(r) for r in shield_frame(tier)]
    for sy, r in enumerate(rows):
        for sx, c in enumerate(r):
            if c == ".":
                continue
            x, y = ox + sx, oy + sy
            assert 0 <= y < 22 and 0 <= x < 22 and SHIELD[y][x] in "fM",                 f"the subject leaves the shield's face at ({x},{y})"
            grid[y][x] = c
    for x, y, c in glints:
        grid[y][x] = c
    return ["".join(r) for r in grid]



# Member badges' subjects (MemberBadges in the bot), by badge key: a fill, outlined at use.
MEMBER_BADGE_SUBJECTS = {
    # Pilier du vocal: a studio microphone in its cradle.
    "voice": (
        "...wssG...",
        "..wssGGg..",
        "..sGsGsg..",
        "..wsGsGg..",
        "G.sGsGsg.G",
        "G.sssGgg.G",
        "G..gggg..G",
        ".G......G.",
        "..GGGGGG..",
        "....Gg....",
        "....Gg....",
        "..sGGGgg.."),
    # Compagnie de SYNCS: her cap — cream spots, one glowing, tan gills, the green LED on its wire.
    "companion": (
        ".....fEEE...Yl",
        "...ffEEEEEE.k.",
        "..fEEwwEEEEEk.",
        ".fEEwwEEEyEEc.",
        ".EEEEEEEEEEcc.",
        "fEyEEEEEwwEccc",
        "EEEEEEEEwwcccr",
        "cJjJjJjJjJjJjc",
        "..JjJjJjJjJj.."),
    # Grosse tête: a question mark.
    "quiz": (
        "..wyyyy..",
        ".wyyyyyA.",
        "yyy...yAa",
        "yy....yAa",
        ".....yAa.",
        "....yAa..",
        "...yAa...",
        "...yAa...",
        ".........",
        "...yAa...",
        "...yAa..."),
    # Pluie d'emotes: a grin.
    "emotes": (
        "....wyyy....",
        "..wyyyyyyy..",
        ".wyyyyyyyyA.",
        ".yyy#yy#yyA.",
        "yyyy#yy#yyAA",
        "yyyyyyyyyyAA",
        "yyy#yyyy#yAa",
        "yyyy####yAAa",
        ".yAyyyyyyAa.",
        "..AAAAAAaa..",
        "....aaaa...."),
    # Toujours là: a gamepad.
    "attended": (
        "..GGGGGGGG..",
        ".sGGGGGGGGg.",
        "sGkGGGGGEGgg",
        "GkkkGGGBGlgg",
        "GGkGGGGGyGgg",
        "GGGGgggggggk",
        "GGgk....kggk",
        ".gk......gk."),
    # Chef d'orchestre: a calendar, one day circled.
    "organised": (
        "...k....k...",
        ".EEkEEEEkEE.",
        ".EEEEEEEEEc.",
        ".wwwwwwwwws.",
        ".wGwGwGwGws.",
        ".wwwwwwwwws.",
        ".wGwGwBwGws.",
        ".wwwwwwwwws.",
        ".wGwGwGwsss.",
        ".ssssssssss."),
    # Main chanceuse: a gift.
    "giveaways": (
        "..yyA..yyA..",
        "..y.yAya.a..",
        "...yyyAaa...",
        "fEEEEyAEEEEc",
        "EEEEEyAEEEcc",
        "cccccyAccccr",
        ".EEEEyAEEEc.",
        ".EEEEyAEEEc.",
        ".EEEEyAEEcc.",
        ".EEEEyAEccc.",
        ".ccccyaccrr."),
    # Chouchou: a sparkling heart.
    "goodbot": (
        "...........w.",
        "..........www",
        ".iii...iii.w.",
        "iIIii.iiiCC..",
        "iIiiiiiiiCC..",
        "iiiiiiiiCCc..",
        ".iiiiiiCCc...",
        "..iiiiCCc....",
        "...iiCCc.....",
        "....iCc......",
        ".....c......."),
    # Famille Plynling: a paw print.
    "breeder": (
        "...ww..ww...",
        "...ws..ws...",
        "...ss..ss...",
        "ww........ww",
        "ws..wwww..ws",
        "ss.wwwwss.ss",
        "..wwwwssss..",
        "..wwsssssG..",
        "...sssssG..."),
    # Pilier d'arcade: an arcade stick.
    "arcade": (
        "...fEE......",
        "..fEEEc.....",
        "..EEEcc.....",
        "...ccc......",
        "....k.......",
        "....k.......",
        "..sGkGGGGG..",
        ".sGGGGGBBGg.",
        "sGGGGGGGGggg",
        "gggggggggkkk",
        "kkkkkkkkkkk."),
    # Nounou: a baby bottle.
    "nanny": (
        ".....JJ.....",
        "....JJJj....",
        "....JJjj....",
        "...iIIiiC...",
        "...iiiiCC...",
        "..wwwwwwss..",
        "..wGwwwwss..",
        "..wwwwwwss..",
        "..wGwwwwss..",
        "..wwwwwwss..",
        "..wGwwwsss..",
        "..sssssGGG.."),
    # Bon voisin: a watering can, its spout to the right, two drops falling.
    "voisin": (
        "..++++......",
        ".+....+.....",
        ".+.wwss...ww",
        ".+wsssGG.wsG",
        "..wsssGGgsG.",
        "..ssGGGgg..B",
        "..sGGGggg...",
        "..gggggg..B."),
    # Assiduité: a flame, a smaller tongue licking up on its right — the streak that mustn't go out.
    "daily": (
        "....E......",
        "....EE.....",
        "...fEE...E.",
        "...fEEc..E.",
        "..fEEEc.EE.",
        "..fEEyEcEc.",
        ".fEEyyEEEcc",
        ".fEyyyyEEcc",
        "fEyywyyaEcc",
        "fEyywwyaacr",
        ".EEyyyaacr.",
        "..ccEEcrr.."),
    # Ancienneté: an old round tree.
    "seniority": (
        "....YllL....",
        "..YllllLLL..",
        ".YllllllLLt.",
        ".lllYllLLLt.",
        "llllllLLLLtt",
        "lllLLLLLLttt",
        ".LLLLLLLLtt.",
        "..tLtjUttt..",
        ".....jU.....",
        ".....jU.....",
        "....jjUU....",
        "..LlLLLLLt.."),
    # ---- Moments (the pink shield)
    # Couronne: a crown, two rubies and a sapphire.
    "crowned": (
        "y....y....y",
        "yy..yyA..Aa",
        "yyA.yAa.yAa",
        "yyyAyyAyAAa",
        "yyyyyyyyAAa",
        "yEyyyByyEAa",
        "yyyyyyyyAAa",
        "AAAAAAAAaao"),
    # Éclair: a lightning bolt.
    "lightning": (
        "....wyyyy",
        "...wyyyA.",
        "..wyyyA..",
        ".wyyyA...",
        "wyyyyyyyA",
        "aaayyyyA.",
        "...yyyA..",
        "..yyyA...",
        "..yyA....",
        ".yyA.....",
        ".yA......",
        "ya......."),
    # Rassemblement: a megaphone.
    "rallier": (
        ".........ws",
        ".......wsss",
        ".....wsssss",
        "kkEEssssssG",
        "kkEEssssssG",
        ".....GGGGGG",
        "...kk..GGGG",
        "...kk....GG"),
    # Ponctualité: an alarm clock.
    "punctual": (
        "..yA....yA..",
        ".yyyyyyyyyA.",
        "yywwwwkwwwAa",
        "yywwwwkwwwAa",
        "yywwwwkwwsAa",
        "yywwwwkkkwAa",
        "yywwwwwwwsAa",
        "yywwwwwwssAa",
        ".yAssssssAa.",
        "..aAAAAAaa..",
        "..k......k.."),
    # Chasse au Quokka: the nemesis himself — small ears, a pointed muzzle, the grin.
    "quokka": (
        "..uU....Uu..",
        ".UjjU..UjjU.",
        ".UjjjjjjjjU.",
        "Ujj#jjjj#jjU",
        "UjjjjjjjjjjU",
        ".UjjJJJJjjU.",
        "..jJJ##JJU..",
        "..UJ#JJ#JU..",
        "...UJ##JU...",
        "....UUUU...."),
    # Générosité: a heart held in two cupped hands.
    "generous": (
        "...EE.EE...",
        "..EfEEEEc..",
        "..EEEEEEc..",
        "A..EEEEc..a",
        "AA..EEc..aa",
        "AA...c...aa",
        "AAAAAAAAAAa",
        "wAAAA#AAAaa",
        ".AAAA#AAaa.",
        "..aAA#Aaa..",
        "...aa#aa..."),
    # ---- Secrets (the dark shield)
    # Oiseau de nuit: an owl.
    "night_owl": (
        "J........j",
        "JJ......jj",
        "JJJJJJJJjU",
        "JyyyjjyyyU",
        "Jy#yjjy#yU",
        "JyyyaayyyU",
        "JJJjaajJJU",
        "JJjJjJjJjU",
        "JjJjJjJjUU",
        ".JjjjjjUU.",
        "..a....a.."),
    # Point de rupture: a burst.
    "breakdown": (
        ".....e......",
        ".e...ee...e.",
        "..eeefeee.e.",
        "..effyyfee..",
        ".eefywwyfe..",
        "eeefywwwyfee",
        "..efyywwyfe.",
        ".eeffyyyfee.",
        "..eeefffee..",
        ".e..eefe..e.",
        "....e..e...."),
    # Quoicoubeh: a question in one bubble, its answer in another.
    "quoicoubeh": (
        ".wwwwww.....",
        "ww##wwss....",
        "wwww#wss....",
        "www#wwss....",
        "wwwwwwss.yy.",
        ".ws#ss..yyya",
        ".s....yyy#aa",
        "s.....yyy#aa",
        "......yyyaao",
        "......yyy#ao",
        "........aoo."),
    # Tron: a lit idea bulb, its rays above it.
    "tron": (
        ".y...yy...y.",
        "..y......y..",
        "....yyyy....",
        "...ywwyyya..",
        "..ywwyyyyao.",
        "..ywyoaoyao.",
        "..yyyoyoyao.",
        "...yyyoyao..",
        "....yyoao...",
        "....sGGg....",
        "....gkkk....",
        "....sGGg....",
        ".....kk....."),
    # Témoin du bug: a space invader.
    "glitch": (
        "..I.....i..",
        "...I...i...",
        "..IIIIIIi..",
        ".Ii.iii.iC.",
        "iiiiiiiiiiC",
        "i.iiiiiiC.C",
        "C.C.....C.C",
        "...CC.CC..."),
    # Le nom interdit: a face gone pale with fear.
    "synthia": (
        "....DDDD....",
        "..DDDDDDDD..",
        ".DBBBBBBBBD.",
        ".ByByByByBy.",
        "yywwwyywwwAa",
        "yyw#wyyw#wAa",
        "yywwwyywwwAa",
        "yyyyy##yyyAa",
        ".yyy####yAa.",
        "..AAy##yAa..",
        "....aaaa...."),
    # Menace: a plug at the end of its cable.
    "threat": (
        "..sG.sG..",
        "..sG.sG..",
        "wsssssssG",
        "sGGGGGGGg",
        "sGGGGGGGg",
        ".gGGGGGg.",
        "..ggggg..",
        "....G....",
        "....G....",
        "...G.....",
        "..G......",
        "GG......."),
    # Trahison: a robot.
    "traitor": (
        ".....E......",
        ".....k......",
        ".wssssssssG.",
        ".sGGGGGGGGg.",
        "gsGxxGGxxGgg",
        "gsGxxGGxxGgg",
        ".sGGGGGGGGg.",
        ".sGkGkGkGGg.",
        ".sGGGGGGGgg.",
        "..gggggggg.."),
    # Premier réveil: dawn — the sun coming up out of the water.
    "first_wake": (
        "cccccccccccc",
        "eeeeeeeeeeee",
        "eeeewyyyeeee",
        "fffwyyyyyfff",
        "ffwyyyyyyyff",
        "aawyyyyyyyaa",
        "BBBBBBBBBBBB",
        "DDBByyyyBBDD",
        "DDDDyyyyDDDD",
        "dDDDDaaDDDDd"),
    # Girouette: a weathervane — the rooster on its arrow, on its pole.
    "weathervane": (
        "..E....a.a..",
        ".yyE..ayaa..",
        "ayyy.ayaao..",
        "..yyyyaao...",
        "...yaaaoo...",
        ".....+......",
        ".a...+...oo.",
        "aaaaaaaaaooo",
        ".a...+...oo.",
        ".....+......",
        "....aaa.....",
        "....ooo....."),
    # Cœur de silicium: a heart and its arrow.
    "heart": (
        "..........sw.",
        "..iii...iJss.",
        ".iIIii.iJiCC.",
        ".iIiiiiJiiCC.",
        ".iiiiiJiiCCc.",
        "..iiiJiiCCc..",
        "...iJiiCCc...",
        "...JiiCCc....",
        "..J..iCc.....",
        "EJ....c......",
        "EE..........."),
    # Chut: a muted speaker.
    "hush": (
        "......G.......",
        ".....wG.......",
        "....wsG.......",
        "...wssG.......",
        "wsssssG.EE..EE",
        "sGGsssG..EEEE.",
        "sGGsssG...EE..",
        "sGGsssG..EEEE.",
        "gggGssG.EE..EE",
        "...gGsG.......",
        "....gGG.......",
        ".....gG......."),
    # Critique: a star, to rate the one who rates.
    "critic": (
        ".....yy.....",
        ".....yy.....",
        "....yyyA....",
        "wyyyyyyyyyAa",
        ".yyyyyyyyAa.",
        "..yyyyyyAa..",
        "..yyyyyAAa..",
        ".yyyAa.yAaa.",
        ".yyA....Aaa.",
        "yA........a."),
    # Mécène: a pebble dropping into the jar, already half full of them.
    "mecene": (
        "........ws",
        "........sG",
        "..........",
        "..wssssg..",
        "..whhhhD..",
        ".whhhhhhD.",
        "wwhhhhhhhD",
        "whhhhhhhhD",
        "whhwshhhhD",
        "whsGg#wshD",
        "wsGgg#sGgD",
        "wGgg#wsGgD",
        ".DDDDDDDD."),
}

# Collection sets: the set's own icon on each tier's shield (badge.<set>_<tier>, the key
# CollectionTiers.Badge looks up).
BADGE_TIERS = (("bronze", "Bronze", "🥉"), ("silver", "Argent", "🥈"), ("gold", "Or", "🥇"),
                   ("platinum", "Platine", "🏅"), ("diamond", "Diamant", "💠"))

for set_key in GROUPS["sets"]:
    for tier, label, medal in BADGE_TIERS:
        icon("badges_sets", f"badge.{set_key[len('set.'):]}_{tier}", f"{ICONS[set_key].name} · {label}", medal,
             *shield(tier, *ICONS[set_key].grid))

# Member paliers: the subject on each tier's shield (badge.<key>_<tier>, MemberBadges.IconKey).
MEMBER_PALIERS = (("voice", "Pilier du vocal", "🎙️"), ("companion", "Compagnie de SYNCS", "💜"),
                  ("quiz", "Grosse tête", "🧠"), ("emotes", "Pluie d'emotes", "😀"),
                  ("attended", "Toujours là", "🎮"), ("organised", "Chef d'orchestre", "📅"),
                  ("giveaways", "Main chanceuse", "🎁"), ("goodbot", "Chouchou", "💖"),
                  ("breeder", "Famille Plynling", "🐾"), ("arcade", "Pilier d'arcade", "🕹️"),
                  ("nanny", "Nounou", "🤲"), ("voisin", "Bon voisin", "🌻"), ("daily", "Assiduité", "🔥"), ("seniority", "Ancienneté", "🎂"),
                  ("mecene", "Mécène", "🪙"))

for badge_key, name, emoji in MEMBER_PALIERS:
    for tier, label, _ in BADGE_TIERS:
        icon("badges_paliers", f"badge.{badge_key}_{tier}", f"{name} · {label}", emoji,
             *shield(tier, *outlined(*MEMBER_BADGE_SUBJECTS[badge_key])))

# Moments and secrets: one shield each (badge.<key>, MemberBadges.IconKey).
MEMBER_MOMENTS = (("crowned", "Couronne", "👑"), ("lightning", "Éclair", "⚡"), ("rallier", "Rassemblement", "📣"),
                  ("punctual", "Ponctualité", "⏰"), ("quokka", "Chasse au Quokka", "🦘"),
                  ("generous", "Générosité", "🤝"))
MEMBER_SECRETS = (("night_owl", "Oiseau de nuit", "🌙"), ("breakdown", "Point de rupture", "💥"),
                  ("quoicoubeh", "Quoicoubeh", "🗣️"), ("tron", "Tron", "💡"), ("glitch", "Témoin du bug", "👾"),
                  ("synthia", "Le nom interdit", "😨"), ("threat", "Menace", "🔌"), ("traitor", "Trahison", "🤖"),
                  ("first_wake", "Premier réveil", "🌅"), ("weathervane", "Girouette", "🔄"),
                  ("heart", "Cœur de silicium", "💘"), ("hush", "Chut", "🤫"), ("critic", "Critique", "⭐"))

for kind, group, badges in (("moment", "badges_moments", MEMBER_MOMENTS), ("secret", "badges_secrets", MEMBER_SECRETS)):
    for badge_key, name, emoji in badges:
        icon(group, f"badge.{badge_key}", name, emoji, *shield(kind, *outlined(*MEMBER_BADGE_SUBJECTS[badge_key])))

# ---- Plynling badges -----------------------------------------------------------------------------
# A Plynling's badges are its own, not its owner's, so they get a frame of their own: a prize rosette
# with two ribbon tails, like a village fair ribbon, in the same SHIELD_TIERS colours as the member
# shields (Bronze reads as Bronze everywhere). plbadge.<palier>_<tier> and plbadge.<moment>, the keys
# BadgeInfo.IconKey looks up. The subject is at most 8×8 so a ring of the medallion shows round it.

# "L" lit pleat, "S" shaded pleat, "M" inner line, "f" field (shaded past the diagonal).
ROSETTE = (
    "......................",
    "..........##..........",
    "......####LL####......",
    ".....#LLMMLLMMLL#.....",
    "....##MLMMMMMMLM##....",
    "...#LMMMffffffMSSM#...",
    "...#LLMffffffffMMM#...",
    "...#MMffffffffffMS#...",
    "...#MMffffffffffMS#...",
    "..#LLMffffffffffMMM#..",
    "..#LLMffffffffffMMM#..",
    "...#MMffffffffffMS#...",
    "...#MMffffffffffMS#...",
    "...#LLMffffffffMMM#...",
    "...#LMSMffffffMSSM#...",
    "....##SMMMMMMMMS##....",
    "....##MMSSMMSSMM##....",
    "....#M####MM####S#....",
    "...#MMMM#.##.#SSSS#...",
    "...#M##M#....#S##S#...",
    "....#..#......#..#....",
    "......................",
)

# Where the glints go on the pleats, in the order the tiers gain them.
ROSETTE_GLINTS = ((7, 3), (4, 6), (11, 2), (3, 10))


def rosette_frame(tier):
    """The bare ROSETTE in a tier's colours, glints included, as rows of characters."""
    lit, shade, inner, field, field_shade, glint, count = SHIELD_TIERS[tier]
    grid = [[{"L": lit, "S": shade, "M": inner, "f": field if x + y <= 20 else field_shade}.get(c, c)
             for x, c in enumerate(r)] for y, r in enumerate(ROSETTE)]
    for x, y in ROSETTE_GLINTS[:count]:
        grid[y][x] = glint
    return ["".join(r) for r in grid]


def rosette(tier, *subject):
    """A 22×22 Plynling badge: the ROSETTE in the tier's colours (SHIELD_TIERS) and the subject (an
    outlined fill of at most 8×8, "." where the rosette shows) on its medallion."""
    rows = [r for r in subject if r.strip(".")]
    left = min(len(r) - len(r.lstrip(".")) for r in rows)
    width = max(len(r.rstrip(".")) for r in rows) - left
    rows = [r[left:left + width].ljust(width, ".") for r in rows]
    assert width <= 10 and len(rows) <= 10, "a rosette's subject is at most 8×8 before its outline"
    ox, oy = (22 - width) // 2, (20 - len(rows)) // 2
    grid = [list(r) for r in rosette_frame(tier)]
    for sy, r in enumerate(rows):
        for sx, c in enumerate(r):
            if c == ".":
                continue
            x, y = ox + sx, oy + sy
            assert ROSETTE[y][x] in "fM", f"the subject leaves the medallion at ({x},{y})"
            grid[y][x] = c
    return ["".join(r) for r in grid]


# Plynling badges' subjects (PlynlingBadges in the bot), by palier or moment key: a fill, outlined at use.
PL_BADGE_SUBJECTS = {
    # Longévité: a small tree.
    "longevity": (
        "..lLLl..",
        ".llLLLL.",
        "lYllLLLt",
        "llllLLtt",
        ".LLLLtt.",
        "...Uu...",
        "...Uu...",
        "..jUuu.."),
    # Joueur: a die showing five.
    "player": (
        "wwwwwwws",
        "w#www#ss",
        "wwwwwwss",
        "www#wwss",
        "wwwwwwss",
        "w#www#ss",
        "wwwwwsss",
        "sssssssG"),
    # Champion: a trophy cup on its foot.
    "champion": (
        ".wyyyyA.",
        "y.wyyA.a",
        "y.yyyA.a",
        ".yyyyAa.",
        "...yA...",
        "...yA...",
        "..JJjj..",
        ".JJJjjju"),
    # Voyageur: a suitcase with its straps (a signpost read as two planks).
    "traveller": (
        "..kkkk..",
        "..k..k..",
        "JJJJJJJj",
        "JJuJJuJj",
        "JJuJEuJj",
        "JJuJJuJj",
        "jjujjujj"),
    # Hôte: a cottage door with a heart on it.
    "host": (
        "..uuuu..",
        ".ujJJju.",
        "ujJEjEju",
        "ujJEEEju",
        "ujJjEjju",
        "ujJjjjyu",
        "ujJjjjju",
        "uuuuuuuu"),
    # Gourmand: a mushroom.
    "gourmet": (
        "..eEEE..",
        ".eEEEwE.",
        "eEwwEEEc",
        "EEwwEEcc",
        "cccccccr",
        "..wwss..",
        "..wwss..",
        "..wsss.."),
    # Pot de colle: a glue pot, its brush standing in it, a drip down the side.
    "cuddly": (
        ".....J..",
        ".....J..",
        "..GGGjG.",
        ".wwwwwws",
        ".BwBBBBb",
        ".BBBBBBb",
        ".BBBBBBb",
        "..bbbbb."),
    # Chouchou du village: a gift box with its bow.
    "beloved": (
        ".yy..yy.",
        "..yAyA..",
        "EEEyAEEc",
        "cccyAccr",
        ".EEyAEc.",
        ".EEyAEc.",
        ".EEyAEc.",
        ".ccyAcr."),
    # Entraînement: a dumbbell.
    "training": (
        "ws....ws",
        "sG....sG",
        "sGGGGGsG",
        "sGggggsG",
        "sG....sG",
        "Gg....Gg"),
    # Niveau: a star.
    "level": (
        "...wy...",
        "...yA...",
        "wyyyyAAa",
        ".yyyyAa.",
        "..yyAa..",
        ".yyAaAa.",
        ".yA..aa."),
    # Athlète: a running shoe (a flexed arm read as a blob at 8×8).
    "athlete": (
        "EEc.....",
        "EIEc....",
        "EEEwEwc.",
        "EEEEEEEc",
        "wwwwwwws"),
    # Sauvé de justesse: a life ring.
    "saved": (
        "..EwwE..",
        ".EEwwEE.",
        "EEEwwEEc",
        "www..wws",
        "www..wss",
        "EEEwsccr",
        ".cEwscc.",
        "..cssc.."),
    # Revenu d'entre les morts: a halo, a sparkle under it.
    "resurrected": (
        ".wyyyyA.",
        "yA....Aa",
        ".AAAAaa.",
        "........",
        "....w...",
        "...wxw..",
        "....w..."),
    # Premier ami: two rings side by side (a handshake didn't read at 8×8).
    "first_friend": (
        ".BBByyy.",
        "B..yB..y",
        "B..yB..y",
        "B..yB..y",
        ".BBByyy."),
    # Meilleur ami: a yellow heart.
    "best_friend": (
        ".yy..yy.",
        "ywyyyyyA",
        "ywyyyyAA",
        "yyyyyyAa",
        ".yyyyAa.",
        "..yyAa..",
        "...Aa..."),
    # En couple: two hearts, pink and red, one over the other.
    "couple": (
        "Iw.II...",
        "IIIII...",
        ".I#EE.EE",
        "..#EEEEc",
        "....EEc.",
        ".....c.."),
    # Guéri: a capsule, red and white.
    "recovered": (
        ".....ws.",
        "....wwss",
        "...wwwss",
        "..EGwss.",
        ".EEEGs..",
        "EIEcc...",
        "Eccc....",
        ".cc....."),
    # Coquet: a top hat with its band.
    "dapper": (
        "..Gkkg..",
        "..Gkkg..",
        "..Gkkg..",
        "..EEEc..",
        "Gkkkkkkg",
        ".gggggg."),
}

# Every palier on each tier's rosette, in PlynlingBadges' catalog order.
PL_BADGE_PALIERS = (("longevity", "Longévité", "🌳"), ("player", "Joueur", "🎲"), ("champion", "Champion", "🏆"),
                    ("traveller", "Voyageur", "🌍"), ("host", "Hôte", "🏠"), ("gourmet", "Gourmand", "🍄"),
                    ("cuddly", "Pot de colle", "🤲"), ("beloved", "Chouchou du village", "🎁"),
                    ("training", "Entraînement", "🏋️"), ("level", "Niveau", "⭐"), ("athlete", "Athlète", "💪"))
PL_BADGE_MOMENTS = (("saved", "Sauvé de justesse", "😮‍💨"), ("resurrected", "Revenu d'entre les morts", "✨"),
                    ("first_friend", "Premier ami", "🤝"), ("best_friend", "Meilleur ami", "💛"),
                    ("couple", "En couple", "💞"), ("recovered", "Guéri", "💊"), ("dapper", "Coquet", "🎩"))

for badge_key, name, emoji in PL_BADGE_PALIERS:
    for tier, label, _ in BADGE_TIERS:
        icon("plynling_badges_paliers", f"plbadge.{badge_key}_{tier}", f"{name} · {label}", emoji,
             *rosette(tier, *outlined(*PL_BADGE_SUBJECTS[badge_key])))

for badge_key, name, emoji in PL_BADGE_MOMENTS:
    icon("plynling_badges_moments", f"plbadge.{badge_key}", name, emoji,
         *rosette("moment", *outlined(*PL_BADGE_SUBJECTS[badge_key])))

# ---- Interface ---------------------------------------------------------------------------------
# Marks the screens print inline (ui.<key>, Helpers/Core/UiIcons), not items. The check is drawn
# small inside its frame on purpose: ✅ fills the whole 22 px and shouts beside a price.

icon("ui", "ui.check", "Coche", "✅", *outlined(
     "..............",
     "..............",
     "..............",
     "..............",
     "..........Yl..",
     ".........lL...",
     "..lL....lL....",
     "...lL..lL.....",
     "....lLlL......",
     ".....LL.......",
     "..............",
     "..............",
     "..............",
     ".............."))


# ---- Soleil-Levant --------------------------------------------------------------------------------
# The Japanese / East Asian collection (CosmeticCollections). Drawn as fills: centred() pads one to
# 14×14 and outlined() wraps it, so the outline never reaches the frame's edge.

def centred(*rows):
    """A fill of at most 12×12, outlined, then centred on the 16×16 frame: the outline adds a cell
    all round, so it stays at least a cell clear of the edge."""
    w = max(len(r) for r in rows)
    assert w <= 12 and len(rows) <= 12, "a Soleil-Levant fill is at most 12×12"
    block = outlined(*(r.ljust(w, ".") for r in rows))            # (h + 2) × (w + 2)
    top, left = (16 - len(block)) // 2, (16 - len(block[0])) // 2
    out = [["."] * 16 for _ in range(16)]
    for j, row in enumerate(block):
        for i, c in enumerate(row):
            out[top + j][left + i] = c
    return ["".join(r) for r in out]


def _fan_fill():
    import math
    rows = [["."] * 12 for _ in range(8)]
    px, py = 5.5, 7.4                                   # the pivot, bottom centre
    for y in range(8):
        for x in range(12):
            dx, dy = x - px, py - y
            r = math.hypot(dx, dy)
            a = math.degrees(math.atan2(dy, dx))       # 0 right .. 180 left
            if r > 6.3 or not 8 <= a <= 172:
                continue
            if r >= 3:
                rows[y][x] = "c" if r > 5.8 else "E" if int((a - 8) // 20.5) % 2 else "f"
            elif r < 1.2:
                rows[y][x] = "a"
            elif int(a - 8) % 41 < 10:
                rows[y][x] = "U"
    return ["".join(r) for r in rows]


def _katana_fill():
    rows = [["."] * 12 for _ in range(12)]
    for i in range(11):                                 # end cap up-right, hilt down-left
        x, y = 11 - i, i
        a, b = ("y", "a") if i == 0 else ("c", "Z") if i < 7 else ("a", "a") if i == 7 else ("w", "T") if i % 2 else ("T", "w")
        rows[y][x] = a
        if y + 1 < 12:
            rows[y + 1][x] = b
    rows[6][3] = rows[9][6] = "y"                     # the tsuba, across the blade at (4, 7)
    return ["".join(r) for r in rows]


icon("accessoires", "cos.accessory.onigiri", "un onigiri", "🍙", *centred(
     ".....ww.....",
     "....wwww....",
     "...wwwwws...",
     "..wwwwwwss..",
     "..wwwwwwws..",
     ".wwwwwwwwss.",
     ".wwTTTTTTss.",
     "wwwTttttTwss",
     "wwwTTTTTTwss",
     ".wwTTTTTTss.",
     "..ssTTTTss.."))

icon("accessoires", "cos.accessory.sugegasa", "un sugegasa", "👒", *centred(
     ".....yy.....",
     "....yAAa....",
     "...yAJAaJ...",
     "..yAAJAaaJ..",
     ".yAJAAJaaJa.",
     "yAAJAAJaaJaa",
     "jjjjjjjjjjjj",
     "..+......+..",
     "...+....+...",
     "....++++...."))

icon("accessoires", "cos.accessory.chapeau_chinois", "un chapeau chinois", "🎎", *centred(
     ".....y.....",
     ".....a.....",
     "....fEc....",
     "...fEEcc...",
     "..fEEEEcc..",
     ".fEEEEEEcc.",
     "fEEEEEEEEcc",
     "ayyyyyyyyaa"))

icon("accessoires", "cos.accessory.kanzashi", "une épingle kanzashi", "🌸", *centred(
     "..........y.",
     ".........a..",
     "...I....a...",
     "..IiI..a....",
     ".IIyII......",
     "..IiI.......",
     ".II.II......",
     "..+..+......",
     "..+...+.....",
     "..E...B....."))

icon("accessoires", "cos.accessory.eventail", "un éventail", "🪭", *centred(*_fan_fill()))

icon("accessoires", "cos.accessory.katana", "un katana", "🗡️", *centred(*_katana_fill()))

icon("themes", "cos.theme.jardin_bambou", "Jardin de bambou", "🎋", *centred(
     ".lL....lL...",
     ".lL..l.lL.l.",
     ".tt.ll.lL.ll",
     ".lL....tt.lL",
     "llL....lL.lL",
     ".lL..lllL.tt",
     ".tt....lL.lL",
     ".lL....lL.lL",
     ".lL....tt.lL",
     ".lL....lL.lL",
     "LLLLLLLLLLLL"))

icon("themes", "cos.theme.torii", "Torii", "⛩️", *centred(
     "k..........k",
     "kkkkkkkkkkkk",
     ".kkkkkkkkkk.",
     "..EEEEEEEE..",
     "..Ec.Ec.Ec..",
     "EEEEEEEEEEEE",
     "..Ec....Ec..",
     "..Ec....Ec..",
     "..Ec....Ec..",
     "..Ec....Ec..",
     ".kkk....kkk."))

icon("cadres", "cos.grave.bambous", "Bambous", "🎋", *centred(
     "tlLlLtlLlLlt",
     "lt........tL",
     "lL........lL",
     "lL........lL",
     "tt........tt",
     "lL........lL",
     "lL........lL",
     "lL........lL",
     "tt........tt",
     "lL........lL",
     "Lt........tL",
     "tlLlLtlLlLlt"))

icon("auras", "cos.aura.koi", "Carpes koï", "🎏", *centred(
     "h..........h",
     "....wwEE....",
     "..wwEEEEw.ff",
     ".wEEwwwEEwf.",
     "wkwwwEEwwwff",
     ".wwwwwwEEwf.",
     "..wwwwwww.ff",
     "....w..w....",
     "h..........h"))


# ---- Batch 3 (8.21.0) ---------------------------------------------------------------------------
# Loose pieces filling thin collections; drawn as fills like Soleil-Levant (centred()).

icon("accessoires", "cos.accessory.bonnet_nuit", "un bonnet de nuit", "🌙", *centred(
     "....BDD.....",
     "...BBDDd....",
     "...BBDyDd...",
     "..BBDDDDDdww",
     "..ByDDDDDdws",
     ".BBDDDDyDd..",
     ".BDDyDDDDd..",
     "wwwwwwwwwwss",
     "wswswswswsss"))

icon("accessoires", "cos.accessory.sucette", "une sucette", "🍭", *centred(
     "..Iiiii.....",
     ".IiwwwwiC...",
     "Iiwiiiwwic..",
     "iwiwwiiwic..",
     "iwiwiwiwic..",
     "iwiiwwiwic..",
     ".iwwiiwiC...",
     "..CciiCC....",
     "......ws....",
     ".......ws...",
     "........ws..",
     ".........ws."))

icon("accessoires", "cos.accessory.chapeau_champignon", "un chapeau-champignon", "🍄", *centred(
     "....EEEE....",
     "..EEwwEEEc..",
     ".EwwwEEEwwc.",
     ".EEwEEEEwwc.",
     "EEEEEwwEEEcc",
     "EwwEEwwEEEcc",
     "EwwEEEEEEccc",
     ".JJJJJJJJJJ."))

icon("accessoires", "cos.accessory.doudou", "un petit doudou", "🧸", *centred(
     ".jjj....jjj.",
     ".jUjjjjjjUj.",
     "..jjjjjjjjU.",
     "..jkjjjjkjU.",
     "..jjjJJjjjU.",
     "..jjJkkJjUU.",
     "...UjJJjUU..",
     "...iiCCii...",
     "..jjjjjjUU..",
     ".jjjjjjjjUU.",
     ".jjjjjjjjUU.",
     "..jjU..jUU.."))

icon("accessoires", "cos.accessory.lunettes_coeur", "des lunettes en cœur", "💕", *centred(
     "Ii.ii..Ii.ii",
     "iiiiC++iiiiC",
     ".iiC....iiC.",
     "..C......C.."))

icon("accessoires", "cos.accessory.cache_oeil", "un cache-œil de pirate", "🏴‍☠️", *centred(
     "+...........",
     ".+..........",
     "..+.........",
     "...+........",
     "....+.......",
     ".....kkkkk+.",
     "....kgkkkk.+",
     "....kkkkkk..",
     "....kkkkkk..",
     ".....kkkk...",
     "......kk...."))

icon("accessoires", "cos.accessory.aureole", "une auréole", "😇", *centred(
     "...yyyyyy...",
     ".yywaaaaayy.",
     "ya........ay",
     "yo........oa",
     ".aaooooooaa.",
     "...oooooo..."))

icon("auras", "cos.aura.coeurs", "Petits cœurs", "💗", *centred(
     ".......Ii.iC",
     ".......iiiiC",
     "........iiC.",
     ".........C..",
     "Iii.iii.....",
     "iwiiiiiC....",
     "iiiiiiiC....",
     ".iiiiiC.....",
     "..iiiC......",
     "...iC.......",
     "....C.......") )

icon("auras", "cos.aura.averse", "Gouttes de pluie", "🌧️", *centred(
     "....wws.....",
     "..wwwwsss...",
     ".wwwssssGs..",
     "wwssssssGGG.",
     ".GGGGGGGGG..",
     "............",
     ".B...B...B..",
     ".h...h...h..",
     "...B...B....",
     "...h...h...."))


# ---- Batch 4 -------------------------------------------------------------------------------------
# The cosmetics that had no icon yet (thèmes, accessoires, cadres), drawn as fills like Soleil-Levant
# (centred()); layered() keeps overlapping pieces apart.

def layered(w, h, *parts):
    """Fills pasted in order on a w×h fill, each part (x, y, rows) with "." for nothing: where a later
    part meets an earlier one it gets a 1-cell "#" rim, so overlapping things stay apart."""
    grid = [["."] * w for _ in range(h)]
    for x0, y0, rows in parts:
        cells = {(x0 + i, y0 + j): c for j, r in enumerate(rows) for i, c in enumerate(r) if c != "."}
        for x, y in cells:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if (nx, ny) not in cells and 0 <= nx < w and 0 <= ny < h and grid[ny][nx] != ".":
                    grid[ny][nx] = "#"
        for (x, y), c in cells.items():
            grid[y][x] = c
    return ["".join(r) for r in grid]


icon("themes", "cos.theme.riviere", "Rivière", "🏞️", *centred(
     ".llLLhBBLLL.",
     "llLLLhBBDLLt",
     "lLLLhBBBDLtt",
     "LLLhBBBDLLtt",
     "LLhBBwBDLttt",
     "LhBBBBDLLsGt",
     "hBBBBBDLsGGg",
     "BBwBBDLLtggt",
     "BBBBDDLtttTt",
     "BBBDDLLttTTT",
     ".DDDLLtttTT."))

icon("themes", "cos.theme.sous_bois", "Sous-bois", "🌳", *centred(
     ".lLLL..lLLL.",
     "lLLLtLlLLLtt",
     "LLttTtLLttTt",
     "tjUTTTTTTjUT",
     "TjUTTTTTTjUT",
     "TjUTTEETTjUT",
     "TjUTEwEcTjUT",
     "TjUTEEccTjUT",
     "TjUlTwsTTjUT",
     "LjUlLwsTLjUL",
     "lLULLwsLLLUl",
     ".LLLLLLLLLL."))

_FIREFLY = (
     "ss.ss",
     ".sks.",
     ".yYy.",
     "yYwYy",
     ".yYy.")

icon("cadres", "cos.grave.lucioles", "Lucioles", "💫", *centred(
     *layered(12, 12, (0, 0, _FIREFLY), (7, 3, _FIREFLY), (2, 7, _FIREFLY))))

_ACORN = (
     "...u..",
     ".JjjU.",
     "JjUjUu",
     "jUjUuu",
     ".Aaao.",
     ".aaoo.",
     "..aoR.",
     "...R..")

icon("cadres", "cos.grave.glands", "Glands", "🌰", *centred(
     *layered(12, 12, (6, 0, _ACORN), (0, 3, _ACORN))))

_FEATHER = (                  # leaning left, lit on its left vane; the right one is its mirror
     ".ww....",
     "wwws...",
     "wwGss..",
     "wwGss..",
     ".wwGs..",
     ".ww.Gs.",
     "..wwGs.",
     "..wwGss",
     "...wGs.",
     "....G..",
     "....G..",
     "....G..")


def _mirrored(rows, colours):
    """A fill flipped left to right, its colours swapped so the light still comes from the left."""
    return tuple("".join(colours.get(c, c) for c in reversed(r)) for r in rows)


icon("cadres", "cos.grave.plumes", "Plumes", "🪶", *centred(
     *layered(12, 12, (0, 0, _FEATHER), (5, 0, _mirrored(_FEATHER, {"w": "D", "s": "h", "G": "b"})))))

icon("cadres", "cos.grave.nuages", "Nuages", "☁️", *centred(
     *layered(12, 11,
              (6, 0, ("..ww..",
                      ".wwwss",
                      "wwwsss",
                      ".hhhh.")),
              (0, 5, ("....www....",
                      "..wwwwwws..",
                      ".wwwwwwwwss",
                      "wwwwwwwwwss",
                      "wwwwwwwwsss",
                      ".shhhhhhhs.")))))

icon("cadres", "cos.grave.coquillages", "Coquillages", "🐚", *centred(
     *layered(12, 12,
              (5, 0, ("..AfA..",
                      ".fAfAo.",
                      "AfAfAfo",
                      "AfAfAfo",
                      ".fAfAo.",
                      "..AfA..",
                      ".AfAfo.")),
              (0, 4, ("..IiIiC..",
                      ".iIiIiIC.",
                      "IiIiIiIiC",
                      "IiIiIiIiC",
                      ".iIiIiIC.",
                      "..IiIiC..",
                      "...iIC...",
                      ".iIiIiCC.")))))

icon("cadres", "cos.grave.bulles_savon", "Bulles de savon", "🫧", *centred(
     *layered(12, 12,
              (0, 4, ("..xxxx..",
                      ".xhhhhB.",
                      "xhwwhhhB",
                      "xhwhhhhB",
                      "xhhhhhhI",
                      "xhhhhhIB",
                      ".BhhhIB.",
                      "..BBBB..")),
              (7, 0, (".xxx.",
                      "xwhhB",
                      "xhhhB",
                      "xhhIB",
                      ".BBB.")),
              (8, 7, (".xx.",
                      "xwhB",
                      "xhIB",
                      ".BB.")))))

icon("cadres", "cos.grave.coeurs", "Cœurs", "💕", *centred(
     *layered(12, 11,
              (7, 0, ("Ii.iC",
                      "iiiiC",
                      ".iiC.",
                      "..C..")),
              (0, 3, (".EE...EE.",
                      "EwEE.EEEc",
                      "EEEEEEEEc",
                      "EEEEEEEcc",
                      ".EEEEEcc.",
                      "..EEEcc..",
                      "...Ecc...",
                      "....c....")))))

icon("cadres", "cos.grave.notes_musique", "Notes de musique", "🎶", *centred(
     "....yyyyyyy.",
     "....aaaaaaa.",
     "....y.....y.",
     "....y.....y.",
     "....y.....y.",
     "....y.....y.",
     "....y.....y.",
     "....y...ywy.",
     "....y..yyaa.",
     "..ywy..yaa..",
     ".yyaa.......",
     ".yaa........"))

icon("cadres", "cos.grave.bonhomme_neige", "Bonhomme de neige", "⛄", *centred(
     "....kkkk....",
     "....kkkk....",
     "..gkkkkkkg..",
     "...wwwwws...",
     "...wkwwks...",
     "...wwwwaaa..",
     "....wwss....",
     "..EEEEEEcc..",
     ".wwwwwEcwss.",
     "wwwwwwcwwsss",
     "wwwwwkwwwsss",
     ".wwwwwwwsss."))

icon("cadres", "cos.grave.mousse", "Mousse", "🌿", *centred(
     *layered(12, 11,
              (7, 3, (".lLl.",
                      "lLLtt",
                      "GsGgg",
                      "sGggk",
                      "Gggkk",
                      ".kkk.")),
              (0, 0, ("..lLl.....",
                      ".lLLLlL...",
                      "lLLLLLLtt.",
                      "LLtLLttLtt",
                      "sGsGGtGGgt",
                      "sGGGGGGggg",
                      "GGGGGGgggk",
                      "GGGGGgggkk",
                      ".gggggkkk.")))))

icon("cadres", "cos.grave.roseaux", "Roseaux", "🌾", *centred(
     "..........u.",
     ".u...u...Uu.",
     "Uu..Uu...Uu.",
     "Uu..Uu...Uu.",
     "Uu..Uu..lUu.",
     "uu..uu..L.L.",
     ".L.l.L.lL.L.",
     ".Ll..L.L..L.",
     ".L...LL...L.",
     ".L...L....L.",
     "BBBBBBBBBBBB",
     "DDDDDDDDDDDD"))

icon("accessoires", "cos.accessory.medaillon", "un médaillon ancien", "📿", *centred(
     "+..........+",
     ".+........+.",
     "..+......+..",
     "...+....+...",
     "....+ya+....",
     "....yyao....",
     "...ywyyao...",
     "...yyEEao...",
     "...yEwEco...",
     "...yaEcoo...",
     "....aooo....",
     ".....oo....."))

icon("accessoires", "cos.accessory.bocal", "un bocal à insectes", "🫙", *centred(
     "..GsssssG...",
     "..ggGkGgg...",
     ".wsssssssg..",
     ".whhhhhhhD..",
     ".whhLhhhhD..",
     ".whLLhEEhD..",
     ".whhLEkEEhD.",
     ".whhLEEkEhD.",
     ".whhhhEEhhD.",
     ".whhhhhhhhD.",
     "..DDDDDDDD.."))

icon("accessoires", "cos.accessory.canne_peche", "une petite canne à pêche", "🎣", *centred(
     "............",
     ".........j+.",
     "........jU+.",
     ".......jU.+.",
     "......jU..+.",
     ".....jU...+.",
     "....jU...EE.",
     "..GjU...Ewc.",
     ".JGG....wws.",
     "JJu......s..",
     "Ju..........",
     "u..........."))

icon("accessoires", "cos.accessory.chapeau_paille", "un chapeau de paille", "👒", *centred(
     "....yyAa....",
     "...yyAAaa...",
     "...yAAAaa...",
     "...EEEEEcc..",
     ".yyAAAAAaaa.",
     "yyAAAAAAAaao",
     ".aaaoooooooo"))

icon("accessoires", "cos.accessory.bonnet", "un bonnet", "🧶", *centred(
     ".....ww.....",
     "....wwss....",
     ".....ss.....",
     "....EEEcc...",
     "...EfEEEcc..",
     "..EfEEEEEcr.",
     "..EEEEEEEcr.",
     ".EEEEEEEEccr",
     ".wswswswswss",
     ".wswswswswss"))

icon("accessoires", "cos.accessory.lanterne", "une petite lanterne", "🪔", *centred(
     "jjjjjjjjjjjU",
     ".....+......",
     "....kkkk....",
     "...EAyyAE...",
     "..EAyywyAo..",
     "..EAyyyyAo..",
     "..EAyyyyAo..",
     "...EAyyAo...",
     "....kkkk....",
     ".....+......",
     ".....E......"))

icon("accessoires", "cos.accessory.couronne_fleurs", "une couronne de fleurs", "💐", *centred(
     "......I.....",
     "..w..IyC..y.",
     ".wys..C..yaA",
     "..sLlLlLlLa.",
     ".lL......Lt.",
     "lL........tt",
     ".Lt......tt.",
     "..LtLtLtLt.."))


# ---- Le potager -----------------------------------------------------------------------------------
# The garden's produce (prod.<slug>, GardenCatalog; emoji pr_<slug>). Fills of at most 12×12 through
# centred(), like the Soleil-Levant ones.

def _wheat_fill():
    return (
        ".....yA.....",
        "....yAay....",
        ".yy.yAay.yy.",
        ".yAyyAayyAy.",
        "..yAyAayAy..",
        ".yy.yAay.yy.",
        ".yAyyAayyAy.",
        "..yAyAayAy..",
        ".....Ja.....",
        ".....jJ.....",
        ".....Jj.....",
        ".....jJ.....",
    )


icon("potager", "prod.carotte", "Carotte", "🥕", *centred(
     "........lL..",
     ".......lLlL.",
     "......lLlL..",
     ".....AaLl...",
     "....AAaao...",
     "...AAaaao...",
     "..AAaaaoR...",
     "..AaaaoR....",
     ".AaaaoR.....",
     ".AaaoR......",
     "..aoR.......",
     "..oR........"))

icon("potager", "prod.salade", "Salade", "🥬", *centred(
     "....lllll...",
     "..lllYllLll.",
     ".lllYllllLl.",
     ".lYlllLllLLl",
     "lllLllYllLLl",
     "llLllllLlLLt",
     "lllllLllLLLt",
     ".lLlllLLLLt.",
     ".LLLLLLLLtt.",
     "..LLLLLLtt..",
     "...tLLLtt..."))

icon("potager", "prod.poireau", "Poireau", "🧅", *centred(
     "..lL....lL..",
     ".lLl...lLl..",
     ".lLLl.lLLl..",
     "..lLLlLLl...",
     "...LLLLL....",
     "....LLL.....",
     "....www.....",
     "....wsw.....",
     "....wsw.....",
     "....wsw.....",
     "...jwsw.....",
     "...jjj......"))

icon("potager", "prod.tomate", "Tomate", "🍅", *centred(
     ".....LL.....",
     "..LL.LlL.LL.",
     "...LLLLLLL..",
     "..EEEEEEEEE.",
     ".EfEEEEEEEEc",
     ".EfEEEEEEEcc",
     ".EEEEEEEEEcc",
     ".EEEEEEEEccr",
     ".EEEEEEEEccr",
     "..EEEEEEccr.",
     "...ccccccr.."))

icon("potager", "prod.potiron", "Potiron", "🎃", *centred(
     ".....uU.....",
     ".....jU.....",
     "..aaaAaaaa..",
     ".aAAaAaAaaaa",
     "aAAfaAaAaaao",
     "aAfaaAaAaaao",
     "aAfaaAaAaaao",
     "aAaaaAaAaaoo",
     ".aaaaAaAaaoo",
     "..aaaoaoaoo."))

icon("potager", "prod.ble", "Blé", "🌾", *centred(*_wheat_fill()))

icon("potager", "prod.orge", "Orge", "🍺", *centred(
     *(r.translate(str.maketrans("yAa", "JjU")) for r in _wheat_fill())))

icon("potager", "prod.lin", "Lin", "🌸", *centred(
     "....BBB.....",
     "...BhBhB....",
     "..BBhhhBB...",
     "..BhhyhhB...",
     "..BBhhhBB...",
     "...BBhBB....",
     ".....L......",
     "..L..L..L...",
     "...L.L.L....",
     "....LLL.....",
     ".....L......",
     ".....L......"))

icon("potager", "prod.sarrasin", "Sarrasin", "🥞", *centred(
     "....yAAy....",
     "..jjjjjjjj..",
     ".jJJJJJJJJj.",
     ".UjjjjjjjjU.",
     "..uuuuuuuu..",
     ".jJJJJJJJJj.",
     ".UjjjjjjjjU.",
     "..uuuuuuuu..",
     ".jJJJJJJJJj.",
     ".UjjjjjjjjU.",
     "..UUUUUUUU.."))

icon("potager", "prod.riz", "Riz", "🍚", *centred(
     "...wwwww....",
     "..wwswwwsw..",
     ".wwwwswwwww.",
     "wwswwwwswwsw",
     "BBBBBBBBBBBB",
     "bBBBBBBBBBBb",
     "bhBBBBBBBBbb",
     ".bBBBBBBBBb.",
     "..bbBBBBbb..",
     "....bbbb...."))

icon("potager", "prod.pomme", "Pomme", "🍎", *centred(
     ".....U.LL...",
     ".....U.LlL..",
     "..EEEUEEEE..",
     ".EEfEEEEEEEc",
     ".EfEEEEEEEEc",
     "EEfEEEEEEEEc",
     "EEEEEEEEEEcc",
     "EEEEEEEEEEcc",
     ".EEEEEEEEccr",
     ".EEEEEEEccr.",
     "..EEEEEccr..",
     "...cEEccr..."))

icon("potager", "prod.poire", "Poire", "🍐", *centred(
     "......UL....",
     ".....YYlL...",
     ".....YYYl...",
     "....YYYYYl..",
     "....YYYYYl..",
     "...YYYYYYll.",
     "..YYYYYYYYl.",
     ".YYyYYYYYYll",
     ".YyYYYYYYYll",
     ".YYYYYYYYlll",
     "..YYYYYYlll.",
     "...llllll..."))

icon("potager", "prod.prune", "Prune", "🍑", *centred(
     ".....UU.....",
     "..MMMMUMMM..",
     ".MMnMMMMMMMV",
     "MMnMMMMMMMVV",
     "MMnMMMMMMMVV",
     "MMMMMMMMMMVV",
     "MMMMMMMMMVVq",
     ".MMMMMMMMVVq",
     ".MMMMMMMVVq.",
     "..MMMMVVVq..",
     "...VVVVqq..."))

icon("potager", "prod.noix", "Noix", "🌰", *centred(
     "...jjjjjj...",
     "..jJJJjJjj..",
     ".jJJJuJJJjjU",
     "jJJJjuJjJJjU",
     "jJJJjuJJJJjU",
     "jJjJJuJJjJjU",
     "jjJJJuJJJjUU",
     ".jjJJuJJjjUU",
     "..jjjuUjjUU.",
     "...UUuUUUU.."))

icon("potager", "prod.oeufs", "Œufs", "🥚", *centred(
     "....wwww....",
     "...wwwwws...",
     "..wwwwwwss..",
     "..wwwwwwss..",
     ".wwwwwwwwss.",
     ".wwwwwwwwss.",
     ".wwwwwwwwss.",
     ".wwwwwwwsss.",
     "..wwwwwssg..",
     "..ssssssgg..",
     "...gggggg..."))

icon("potager", "prod.lait", "Lait", "🥛", *centred(
     "....BBBB....",
     "....ssss....",
     "...swwwws...",
     "..swwwwwws..",
     "..swBBBBws..",
     "..swBBBBws..",
     "..swwwwwws..",
     "..swwwwwws..",
     "..ssssssgg.."))

icon("potager", "prod.poulet", "Poulet", "🍗", *centred(
     "...aaaaa....",
     "..aAAAAaa...",
     ".aAffAAAaa..",
     ".aAfAAAAaao.",
     ".aAAAAAAaao.",
     "..aAAAAaaoo.",
     "...aaaaooo..",
     ".....Jo.....",
     ".....ws.....",
     "....wsws...."))

icon("potager", "prod.porc", "Porc", "🥓", *centred(
     "..EEEEEEEEE.",
     ".EEIIEEEIIEE",
     "EEIwwIEEIwIE",
     "EEEIIEEEEIEc",
     ".EEEEEEEEEcc",
     "..cEEEEEEcc."))

icon("potager", "prod.miel", "Miel", "🍯", *centred(
     "...jjjjjj...",
     "..jjjjjjjj..",
     "..sAAAAAAs..",
     ".sAyyAAAAAas",
     ".sAAAwwwwAas",
     ".sAAAAAAAaas",
     ".saAAAAAaaas",
     "..saaaaaass.",
     "...aaaaaa..."))

icon("potager", "prod.cire", "Cire", "🕯️", *centred(
     ".....A......",
     "....AyA.....",
     "....AyA.....",
     ".....U......",
     "...wwwwws...",
     "...wwwwws...",
     "...wwwwws...",
     "...wwwwws...",
     "...wwwwss...",
     "..jjjjjjjj..",
     "...UUUUUU..."))

icon("potager", "prod.poisson", "Poisson", "🐟", *centred(
     "....bBBB....",
     "..BBBBBBBb.b",
     ".BwdBBBBBbbb",
     "BBBBBhBBBb.b",
     "hhBBBBBBBb..",
     ".hhhBBBbb...",
     "...hhhhh...."))

icon("potager", "prod.ecrevisses", "Écrevisses", "🦞", *centred(
     "EE........EE",
     "EcE.EEEE.EcE",
     ".EEEEEEEEEE.",
     "..EEdEEdEE..",
     "...EEEEEE...",
     "..EcEEEEcE..",
     "...EEEEEE...",
     "..EcEEEEcE..",
     "...cEEEEc...",
     "....EEEE....",
     "...EE..EE..."))

icon("potager", "prod.crevettes", "Crevettes", "🦐", *centred(
     "....IIII....",
     "..IIIiiII...",
     ".IIwdIiiII..",
     ".IIIIIiiII..",
     "..IIIIiiI...",
     "...IIiiII...",
     "..IIiiIfI...",
     ".IIiiIffI...",
     ".IiiIfff....",
     "..III.ff...."))

icon("potager", "prod.huitres", "Huîtres", "🦪", *centred(
     "....gGGg....",
     "..gGGsGGGg..",
     ".gGsGGsGGGg.",
     "gGsGGsGGGsGg",
     "gGGsGGsGGGgg",
     ".gGGGGGGGggg",
     "..ggwwwwgg..",
     "...gggggg..."))
