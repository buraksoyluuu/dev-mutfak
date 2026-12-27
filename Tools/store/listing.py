"""App Store metinleri (6 dil). Sınırlar: ad 30, alt başlık 30, anahtar 100, tanıtım 170, açıklama 4000."""
SITE = "https://buraksoyluuu.github.io/dev-mutfak"
T = {
"en-US": dict(name="Giant Juice: Cooking Games", subtitle="Slice Fruit, Run an Idle Shop",
 keywords="blender,kitchen,restaurant,chef,food,smoothie,cut,offline,casual,summer,animal,watermelon,cafe",
 promo="Slice giant fruit, stir the pot and out-serve four rival chefs. A new egg hatches tomorrow. What is inside?",
 desc="""Giant fruit falls from the sky. Slice it, cook it, serve it!

Swipe your knife and the fruit really splits where you cut. The pieces tumble into a smiling pot, turn into juice, and a hungry line of animals is waiting.

SLICE
• Giant watermelons, coconuts, pineapples and more, cut in any direction
• Golden fruit, bomb rounds and one enormous fruit bigger than the beach

COOK AND SERVE
• Spin your finger to stir the pot and catch the golden cup
• Swoosh along the counter to serve everyone in one go

BEAT THE RIVAL CHEFS
• Four rivals, four tricks: one steals cups, one armors your fruit
• Every level is a short race with a big finale

COME BACK TOMORROW
• An egg arrives with your first win of the day and hatches the next real day
• Eight pets, each with its own helping power
• A new daily game and a shelf full of the giant's lost things

Play offline. No account needed.

The game is free to play. It contains ads and optional in-app purchases. Players under 13 see child-safe, non-personalized ads, and purchases are behind a parental gate."""),
"tr": dict(name="Dev Mutfak: Yemek Oyunu", subtitle="Meyve kes, pişir, servis et",
 keywords="meyve,kesme,aşçı,restoran,smoothie,blender,karpuz,hayvan,internetsiz,yaz,kafe,bıçak,eğlenceli,mutfak",
 promo="Dev meyveleri kes, kazanı karıştır, dört rakip aşçıyı geç. Yarın yeni bir yumurta çatlıyor. İçinden kim çıkacak?",
 desc="""Gökten dev meyveler düşüyor. Kes, pişir, servis et!

Bıçağını kaydır, meyve tam kestiğin yerden ayrılsın. Parçalar gülen kazana dolar, meyve suyuna döner. Tezgâhta acıkmış bir hayvan kuyruğu bekliyor.

KES
• Dev karpuz, hindistan cevizi, ananas ve dahası, istediğin yönde kesilir
• Altın meyveler, bombalı turlar ve sahilden büyük tek bir dev meyve

PİŞİR VE DAĞIT
• Parmağını döndürüp kazanı karıştır, altın bardağı yakala
• Tezgâh boyunca savur, herkese tek seferde servis yap

RAKİP AŞÇILARI GEÇ
• Dört rakip, dört numara: biri bardak çalar, biri meyveni zırhlar
• Her bölüm kısa bir yarış ve büyük bir final

YARIN YİNE GEL
• Günün ilk galibiyetinde bir yumurta gelir, gerçek ertesi gün çatlar
• Her birinin kendi gücü olan sekiz dost
• Her gün yeni bir oyun ve devin kayıp eşyalarıyla dolan bir raf

İnternetsiz oynanır. Hesap gerekmez.

Oyun ücretsizdir. Reklam ve isteğe bağlı uygulama içi satın alma içerir. 13 yaşından küçüklere kişiselleştirilmemiş, çocuklara uygun reklam gösterilir; satın alma ebeveyn kapısının arkasındadır."""),
"de-DE": dict(name="Giant Juice: Kochspiele", subtitle="Obst schneiden und servieren",
 keywords="obst,schneiden,saft,küche,restaurant,koch,essen,smoothie,mixer,offline,sommer,tiere,cafe,messer",
 promo="Schneide Riesenobst, rühre den Topf und schlage vier Köche. Morgen schlüpft ein neues Ei. Wer steckt drin?",
 desc="""Riesiges Obst fällt vom Himmel. Schneiden, kochen, servieren!

Wische mit dem Messer und das Obst teilt sich genau dort, wo du schneidest. Die Stücke purzeln in einen lachenden Topf, werden zu Saft, und eine hungrige Tierschlange wartet schon.

SCHNEIDEN
• Riesige Melonen, Kokosnüsse, Ananas und mehr, in jede Richtung
• Goldenes Obst, Bombenrunden und eine Frucht, größer als der Strand

KOCHEN UND SERVIEREN
• Dreh den Finger, rühre den Topf und fang den goldenen Becher
• Wische über die Theke und bediene alle auf einmal

SCHLAG DIE RIVALEN
• Vier Rivalen, vier Tricks: Einer klaut Becher, einer panzert dein Obst
• Jedes Level ist ein kurzes Rennen mit großem Finale

KOMM MORGEN WIEDER
• Mit dem ersten Sieg des Tages kommt ein Ei, das am nächsten echten Tag schlüpft
• Acht Tierfreunde, jeder mit eigener Kraft
• Jeden Tag ein neues Spiel und ein Regal voller Schätze des Riesen

Offline spielbar. Kein Konto nötig.

Das Spiel ist kostenlos und enthält Werbung sowie optionale In-App-Käufe. Unter 13 Jahren gibt es nur kindgerechte, nicht personalisierte Werbung, und Käufe liegen hinter einer Elternsperre."""),
"es-ES": dict(name="Giant Juice: Juegos de cocina", subtitle="Corta fruta y sirve zumos",
 keywords="fruta,cortar,zumo,jugo,restaurante,chef,comida,batido,licuadora,sin internet,verano,animales,cafe",
 promo="Corta fruta gigante, remueve la olla y gana a cuatro chefs rivales. Mañana nace un huevo nuevo. ¿Quién será?",
 desc="""Cae fruta gigante del cielo. ¡Córtala, cocínala y sírvela!

Desliza el cuchillo y la fruta se parte justo por donde cortas. Los trozos caen en una olla sonriente, se convierten en zumo y una fila de animales hambrientos espera.

CORTA
• Sandías, cocos, piñas gigantes y más, en cualquier dirección
• Fruta dorada, rondas con bombas y una fruta más grande que la playa

COCINA Y SIRVE
• Gira el dedo para remover la olla y atrapa el vaso dorado
• Desliza por el mostrador y sirve a todos de una vez

GANA A LOS CHEFS RIVALES
• Cuatro rivales, cuatro trucos: uno roba vasos, otro blinda tu fruta
• Cada nivel es una carrera corta con un gran final

VUELVE MAÑANA
• Con tu primera victoria del día llega un huevo que nace al día siguiente
• Ocho mascotas, cada una con su poder
• Un juego nuevo cada día y una estantería con los objetos perdidos del gigante

Se juega sin conexión. No necesitas cuenta.

El juego es gratis. Incluye anuncios y compras opcionales. Los menores de 13 años ven solo anuncios aptos para niños y no personalizados, y las compras están tras un control parental."""),
"fr-FR": dict(name="Giant Juice : Jeux de cuisine", subtitle="Coupe des fruits et sers",
 keywords="fruit,couper,jus,restaurant,chef,nourriture,smoothie,mixeur,hors ligne,ete,animaux,cafe,couteau",
 promo="Coupe des fruits géants, remue la marmite et bats quatre chefs rivaux. Demain, un nouvel œuf éclot. Qui est dedans ?",
 desc="""Des fruits géants tombent du ciel. Coupe, cuisine et sers !

Glisse ton couteau et le fruit se fend exactement là où tu coupes. Les morceaux tombent dans une marmite souriante, deviennent du jus, et une file d'animaux affamés attend.

COUPE
• Pastèques, noix de coco, ananas géants et plus, dans tous les sens
• Fruits dorés, manches à bombes et un fruit plus grand que la plage

CUISINE ET SERS
• Tourne le doigt pour remuer la marmite et attrape le gobelet doré
• Glisse le long du comptoir pour servir tout le monde d'un coup

BATS LES CHEFS RIVAUX
• Quatre rivaux, quatre ruses : l'un vole des gobelets, l'autre blinde tes fruits
• Chaque niveau est une course courte avec une grande finale

REVIENS DEMAIN
• Ta première victoire du jour apporte un œuf qui éclot le lendemain
• Huit compagnons, chacun avec son pouvoir
• Un nouveau jeu chaque jour et une étagère pleine des objets perdus du géant

Jouable hors ligne. Aucun compte requis.

Le jeu est gratuit. Il contient des publicités et des achats facultatifs. Les moins de 13 ans voient uniquement des publicités adaptées aux enfants et non personnalisées, et les achats sont protégés par un contrôle parental."""),
"pt-BR": dict(name="Giant Juice: Jogo de Cozinha", subtitle="Corte frutas e sirva sucos",
 keywords="fruta,cortar,suco,restaurante,chef,comida,vitamina,liquidificador,offline,verao,animais,cafe,faca",
 promo="Corte frutas gigantes, mexa a panela e vença quatro chefs rivais. Amanhã um novo ovo choca. Quem está lá dentro?",
 desc="""Frutas gigantes caem do céu. Corte, cozinhe e sirva!

Deslize a faca e a fruta se parte bem onde você corta. Os pedaços caem numa panela sorridente, viram suco, e uma fila de animais famintos espera.

CORTE
• Melancias, cocos, abacaxis gigantes e mais, em qualquer direção
• Frutas douradas, rodadas com bombas e uma fruta maior que a praia

COZINHE E SIRVA
• Gire o dedo para mexer a panela e pegue o copo dourado
• Deslize pelo balcão e sirva todo mundo de uma vez

VENÇA OS CHEFS RIVAIS
• Quatro rivais, quatro truques: um rouba copos, outro blinda sua fruta
• Cada fase é uma corrida curta com uma grande final

VOLTE AMANHÃ
• A primeira vitória do dia traz um ovo que choca no dia seguinte
• Oito bichinhos, cada um com seu poder
• Um jogo novo por dia e uma estante com os objetos perdidos do gigante

Joga offline. Não precisa de conta.

O jogo é grátis. Contém anúncios e compras opcionais. Menores de 13 anos veem apenas anúncios adequados para crianças e não personalizados, e as compras ficam atrás de um controle dos pais."""),
}
CAP = {
"en-US": ["Slice giant fruit\nany way you like", "One fruit bigger\nthan the beach", "Stir the pot,\ncatch the golden cup", "Serve everyone\nin one swoosh", "A new friend\nhatches tomorrow", "Beat four\nrival chefs"],
"tr": ["Dev meyveleri\ndilediğin gibi kes", "Sahilden büyük\ntek bir meyve", "Kazanı karıştır,\naltın bardağı kap", "Bir savuruşta\nherkese servis", "Yarın yeni\nbir dost çatlıyor", "Dört rakip\naşçıyı geç"],
"de-DE": ["Schneide Riesenobst\nin jede Richtung", "Eine Frucht, größer\nals der Strand", "Rühr den Topf,\nfang den Goldbecher", "Bediene alle\nmit einem Wisch", "Morgen schlüpft\nein neuer Freund", "Schlag vier\nrivalisierende Köche"],
"es-ES": ["Corta fruta gigante\ncomo quieras", "Una fruta más grande\nque la playa", "Remueve la olla,\natrapa el vaso dorado", "Sirve a todos\nde una pasada", "Mañana nace\nun nuevo amigo", "Gana a cuatro\nchefs rivales"],
"fr-FR": ["Coupe des fruits\ngéants à ta façon", "Un fruit plus grand\nque la plage", "Remue la marmite,\nvise le gobelet doré", "Sers tout le monde\nd'un seul geste", "Demain, un nouvel\nami éclot", "Bats quatre\nchefs rivaux"],
"pt-BR": ["Corte frutas gigantes\ndo seu jeito", "Uma fruta maior\nque a praia", "Mexa a panela,\npegue o copo dourado", "Sirva todo mundo\nde uma vez", "Amanhã nasce\num novo amigo", "Vença quatro\nchefs rivais"],
}
for l, t in T.items():
    for k, n in (("name", 30), ("subtitle", 30), ("keywords", 100), ("promo", 170), ("desc", 4000)):
        assert len(t[k]) <= n, (l, k, len(t[k]))

# 1.0.0'dan sonra gelen yenilikler
NEW = {
    "en-US": "• Slice exactly where you swipe. Draw an X, a Z or a star for bonus juice!\n• Weekly league and a three-match cup final\n• Your friends dive in to help, and grow when you feed them\n• New levels: a thief monkey, frozen fruit and night slicing\n• New shop items: Friend outfits and Champion knife\n• Reminders you control, and a welcome-back gift",
    "tr": "• Meyve tam çizdiğin yerden kesilir. X, Z ya da yıldız çiz, fazladan su kap!\n• Haftalık lig ve üç maçlık kupa finali\n• Dostların sahneye inip yardım eder, mama verdikçe büyür\n• Yeni bölümler: hırsız maymun, buzlu meyve, gece kesimi\n• Mağazada yeni: Dost kostümleri ve Kupa bıçağı\n• Kapatıp açabildiğin hatırlatmalar ve dönüş hediyesi",
    "de-DE": "• Die Frucht teilt sich genau dort, wo du wischst. Zeichne ein X, ein Z oder einen Stern für Extrasaft!\n• Wöchentliche Liga und ein Pokalfinale mit drei Spielen\n• Deine Freunde helfen mit und wachsen, wenn du sie fütterst\n• Neue Level: diebischer Affe, gefrorenes Obst und Schneiden bei Nacht\n• Neu im Shop: Freunde-Outfits und Pokalmesser\n• Erinnerungen, die du steuerst, und ein Willkommensgeschenk",
    "es-ES": "• La fruta se corta justo por donde deslizas. ¡Dibuja una X, una Z o una estrella y gana más zumo!\n• Liga semanal y una final de copa de tres partidos\n• Tus amigos bajan a ayudarte y crecen si les das de comer\n• Niveles nuevos: mono ladrón, fruta congelada y corte nocturno\n• Novedades en la tienda: Trajes de amigos y Cuchillo campeón\n• Avisos que tú controlas y un regalo de bienvenida",
    "fr-FR": "• Le fruit se coupe là où tu glisses. Dessine un X, un Z ou une étoile pour plus de jus !\n• Une ligue chaque semaine et une finale de coupe en trois matchs\n• Tes amis viennent t'aider et grandissent quand tu les nourris\n• Nouveaux niveaux : singe voleur, fruits gelés et coupe de nuit\n• Nouveau en boutique : Tenues des amis et Couteau champion\n• Des rappels que tu contrôles et un cadeau de retour",
    "pt-BR": "• A fruta se corta bem onde você desliza. Desenhe um X, um Z ou uma estrela e ganhe mais suco!\n• Liga semanal e uma final de taça com três partidas\n• Seus amigos descem para ajudar e crescem quando você os alimenta\n• Fases novas: macaco ladrão, fruta congelada e corte noturno\n• Novidades na loja: Trajes dos amigos e Faca campeã\n• Lembretes que você controla e um presente de volta",
}
for _l, _n in NEW.items(): T[_l]["new"] = _n
