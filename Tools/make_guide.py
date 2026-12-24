"""Writes the defense guide as HTML; Edge then prints it to PDF (correct Arabic shaping)."""
import sys,html
concepts=[
("What is Augmented Reality?","الـ AR يعني بنضيف حاجات رقمية (3D، صوت، نص) فوق العالم الحقيقي اللي الكاميرا شايفاه. إحنا شايفين الترابيزة الحقيقية، وفوق الكارت المطبوع بتظهر حلبة المصارعة. الفرق عن الـ VR إن الـ VR بيبدّل العالم كله، لكن الـ AR بيزوّد عليه."),
("What is Vuforia Engine?","مكتبة (SDK) جاهزة للـ AR بتشتغل جوه Unity. شغلها إنها تتعرف على الصورة في كادر الكاميرا وتحسب مكانها وزاويتها (Pose). إحنا مكتبناش الـ computer vision بإيدينا، Vuforia هي اللي بتعمله."),
("Why did we use Unity?","عشان فيه كل اللي محتاجينه في مكان واحد: 3D، إضاءة، Particles، صوت، UI، وكود C#. وكمان بيطلع نفس المشروع على Windows و Android، و Vuforia ليها package رسمي ليه."),
("What is an Image Target?","صورة عادية مطبوعة Vuforia تقدر تتعرف عليها. بتدور فيها على Features، يعني زوايا حادة وتباين عالي. كل ما النقط دي أكتر وموزعة ومش متكررة، التتبع يبقى أثبت والـ rating أعلى."),
("What is a Device Database?","ملفين بنحملهم من Vuforia: ملف XML فيه اسم الـ target ومقاسه، وملف DAT فيه بيانات الـ features. اسمها Device عشان متخزنة جوه التطبيق، فالتعرف على الصورة بيحصل على الجهاز نفسه."),
("Why do we need a License Key?","كود بيعرّف التطبيق عند Vuforia وبيشغّل المحرك. من غيره Vuforia مش هتعمل الـ target. المفتاح سري، عشان كده مش مكتوب في التقرير ولا في الـ ZIP."),
("How does ARCamera work?","هي كاميرا Unity ومعاها VuforiaBehaviour. بتعمل حاجتين: بترسم صورة الكاميرا الحقيقية في الخلفية، وبتستخدم الـ Pose عشان الـ 3D يترسم من نفس زاوية الكاميرا الحقيقية."),
("Why is ArenaRoot a child of ImageTarget?","في Unity الـ child بيتحرك ويلف مع الـ parent. Vuforia بتحرّك الـ ImageTarget مع الكارت، فكل الحلبة بتتحرك معاه لوحدها. وكمان نقدر نخفي كل حاجة بسطر واحد: arenaRoot.SetActive(false)."),
("How does target detection work?","Vuforia بتقارن الـ features في كل frame باللي في الـ database. لما تلاقي تطابق كفاية الـ Status يبقى TRACKED، وتنادي الـ event اللي اسمه OnTargetStatusChanged، والكود بتاعنا يشغّل HandleTargetFound."),
("How does target loss work?","لما الـ Status ميبقاش TRACKED بنشغّل HandleTargetLost. بنستنى نص ثانية (Grace time) والصوت بيقل تدريجي. لو الكارت رجع بنكمل عادي، ولو مرجعش بنوقف المؤثرات ونخفي الحلبة."),
("What is a Coroutine?","Function تقدر تقف وتكمل بعدين باستخدام yield return، من غير ما التطبيق يهنّج. بتشتغل على نفس الـ main thread، يعني هي مش Thread جديد."),
("How does the entrance sequence work?","Coroutine واحدة اسمها RunTimeline مدتها 8 ثواني: ضلمة، بعدين spotlights ودخان، بعدين اسم JOHN CENA وشرار، بعدين الجمهور والـ confetti، وفي ثانية 7 الجرس."),
("How does the Particle System work?","بيطلّع عدد كبير من الصور الصغيرة، وكل واحدة ليها عمر وسرعة وحجم ولون. استخدمناه للدخان والشرار والـ confetti والفلاشات. عاملينه Simulation Space = Local عشان الجزيئات تفضل لازقة في الكارت."),
("How does AudioSource work?","الـ AudioClip هو ملف الصوت، والـ AudioSource هو السماعة اللي بتشغّله، والـ AudioListener هو الودن (على الكاميرا). Play بتبدأ الصوت من الأول، و PlayOneShot بتشغّل صوت قصير فوق اللي شغال."),
("What is Raycasting?","بنبعت خط وهمي من الكاميرا من مكان اللمسة. لو الخط خبط في الـ BoxCollider بتاع عرض البطل، بنفتح الـ information card."),
("How do UI buttons work?","كل Button عنده event اسمه onClick. في UIController بنقول له AddListener، يعني لما يتداس ينادي function معينة. الـ EventSystem هو اللي بيوصل اللمسة للزرار."),
("How does the Android build work?","Unity بتحوّل C# لـ C++ عن طريق IL2CPP، وبعدين الـ NDK يعمله compile لـ ARM64، و Gradle يجمع الكود والصور والصوت في ملف APK واحد."),
("How did we optimize performance?","الجمهور بيستخدم GPU Instancing و 6 meshes بس. فيه 3 spotlights حقيقيين و Directional Light، والباقي meshes بتنوّر. دمجنا الأجزاء الثابتة، والجمهور كله بيتحرك من script واحد، ومفيش Find جوه Update."),
]
scripts=[
("ARTrackingController.cs","بيسمع Vuforia ويقرر الحلبة تظهر ولا تستخبى.","ده الكوبري بين Vuforia وباقي المشروع. من غيره الحلبة هتفضل ظاهرة على طول.",
 ["arenaRoot: كل الـ 3D","lostGraceSeconds = 0.5: مهلة قبل الإخفاء","replayAfterSeconds = 10: لو الغياب أطول، الدخول يتعاد","targetIsTracked: هل الكارت متشاف دلوقتي"],
 ["OnTargetStatusChanged(): Vuforia بتناديها","HandleTargetFound() / HandleTargetLost()","ShowArena(): دخول كامل ولا رجوع سريع","HideAfterGrace(): Coroutine للإخفاء"],
 "بينادي EntranceSequence و ArenaAudioManager و ArenaController و UIController.",
 [("ليه فيه grace time؟","عشان frame واحد مهزوز ميعيدش العرض من الأول."),("ليه الـ script على ImageTarget مش ArenaRoot؟","لأن ArenaRoot بيتقفل، ولو الـ script عليه الـ Coroutine هتقف.")]),
("ArenaController.cs","بينفذ أوامر المستخدم: تكبير، لف، reset، إضاءة، وبيقرا الماوس واللمس.","بيجمع كل التحكم في مكان واحد بدل ما كل زرار يعمل شغله لوحده.",
 ["CurrentSize: الحجم الحالي","minimumSize / maximumSize: من 0.5 لـ 2","degreesPerPixel: سرعة اللف","tapMaxPixels = 15: الفرق بين tap و drag"],
 ["SetSize(): بتستخدم Mathf.Clamp","Rotate() و ResetView()","ReadPinch(): صباعين","ReadPointer(): drag أو tap","IsOverUI(): بتمنع اللمس يعدّي من الزراير"],
 "بياخد أوامر من UIController، وبينادي Lighting و Audio و Crowd و ChampionInfo.",
 [("الـ pinch شغال إزاي؟","بقسم المسافة بين الصباعين دلوقتي على المسافة في الـ frame اللي فات."),("إزاي بتفرق بين tap و drag؟","لو الحركة أقل من 15 pixel يبقى tap.")]),
("EntranceSequence.cs","بيشغّل عرض الدخول اللي مدته 8 ثواني بالترتيب.","عشان التوقيت كله يبقى في function واحدة سهلة القراءة.",
 ["timeline: الـ Coroutine الشغالة","IsPlaying: العرض شغال ولا لأ","smoke / sparks / confetti / dust","championDisplay: عرض البطل"],
 ["Play(): بتعمل Cancel الأول وبعدين تبدأ","RunTimeline(): الخطوات","Cancel(): توقف وتمسح الجزيئات","SkipToInteractive(): رجوع سريع"],
 "بيناديه ARTrackingController وزرار Replay، وهو بينادي Lighting و Audio و Crowd.",
 [("لو دوست Replay مرتين؟","Play بتعمل Cancel الأول، فمفيش عرضين فوق بعض."),("ليه Coroutine مش Update؟","الخطوات بتتقري بالترتيب من غير timers كتير.")]),
("CrowdController.cs","بيحرّك الجمهور: نط وتمايل.","Script واحد أخف بكتير من Animator لكل شخص.",
 ["people[]: كل الأشخاص واليفط","baseIntensity: الحماس العادي","reactionStrength: حماس مؤقت","timeOffsets[] و speeds[]: قيم عشوائية"],
 ["SetIntensity(): من 0 لـ 1","React(): حماس لمدة 3 ثواني","MovePerson(): حركة بـ Mathf.Sin"],
 "بيناديه EntranceSequence و ArenaController.",
 [("ليه Mathf.Sin؟","بتدي قيمة بتطلع وتنزل بنعومة، مناسبة للنط."),("ليه offsets عشوائية؟","عشان الناس متتحركش كلها مع بعض زي الروبوتات.")]),
("ArenaLighting.cs","بيتحكم في كل الإضاءة وحركة الـ spotlights والفلاشات.","الإضاءة هي اللي بتعمل الإحساس السينمائي.",
 ["ringLight / redLight / blueLight: لمبات حقيقية","movingHeads[]: الكشافات المتحركة","beamNow و beamWanted: السطوع الحالي والمطلوب","IsCinematic: عرض ولا هادي"],
 ["StartDark() و StartSpotlights() و RevealName()","ShowFullArena()","SetCinematicMode()","SweepSpotlights(): بتلف الكشافات"],
 "بيناديه EntranceSequence و ArenaController، وبيبعت السطوع للـ shaders بـ Shader.SetGlobalFloat.",
 [("الـ beams دي لمبات حقيقية؟","لأ، cones شفافة بتنوّر، عشان اللمبات الحقيقية تقيلة على الموبايل."),("ليه MoveTowards؟","عشان النور يتغير بالتدريج مش مرة واحدة.")]),
("ArenaAudioManager.cs","بيشغّل كل الأصوات ويعمل mute و fade.","عشان الأصوات متتداخلش والصوت العام يبقى تحت تحكم واحد.",
 ["crowdSource / bellSource / entranceSource / effectsSource","masterVolume: الصوت العام","crowdWanted: مستوى الجمهور المطلوب","customEntranceMusic: مكان لموسيقى مرخصة"],
 ["StartCrowd() و SetCrowdLevel()","PlayBell() و PlayCheer()","ToggleMute()","FadeOut() و StopAll()"],
 "بيناديه Tracking و Entrance و ArenaController و UIController.",
 [("إزاي منعت التداخل؟","كل نوع صوت ليه AudioSource، و Play بتعيد الصوت من الأول."),("الأصوات جبتوها منين؟","متولدة بالكود (synthesized)، مش متحملة من النت.")]),
("ChampionInfo.cs","بيخزن معلومات John Cena ويعرف لو المستخدم داس على العرض.","بيفصل البيانات عن الـ UI.",
 ["fullName و height و career: البيانات","arCamera","championCollider: صندوق مش مرئي للمس"],
 ["TrySelect(): بتعمل Raycast","GetLabels() و GetValues(): النص للكارت"],
 "ArenaController بيناديه عند الـ tap، وهو بينادي UIController.ShowInformation().",
 [("ليه محتاج Collider؟","الـ Physics.Raycast مبيشوفش غير الـ Colliders."),("إيه ScreenPointToRay؟","بتحوّل نقطة على الشاشة لخط في الـ 3D.")]),
("UIController.cs","بيوصّل الزراير بالـ functions ويحدّث النصوص.","الـ UI منفصل عن منطق الحلبة، فتغيير الشكل ميكسرش الكود.",
 ["statusText: رسالة التتبع","controlPanel (CanvasGroup): بيقفل كل الزراير","informationCard","soundLabel و lightsLabel"],
 ["Connect(): بتعمل AddListener","ShowTrackingStatus()","ShowInformation() و HideInformation()"],
 "بينادي ArenaController و ArenaAudioManager، وبياخد البيانات من ChampionInfo.",
 [("زرار ACTION بيعمل إيه؟","بينادي DoWrestlerMove، فالمصارع يعمل الحركة اللي عليها الدور."),("ليه الزراير باهتة في الأول؟","الـ CanvasGroup مقفول لحد ما الـ target يظهر."),("الـ UI بيناسب أي شاشة إزاي؟","Canvas Scaler بـ reference 1920x1080.")]),
("WrestlerAnimator.cs","بيحرّك المصارع الأصلي NILE FALCON: backflip ونط وجري وعضلات.","عشان يبقى فيه شخصية 3D بتتحرك فعلاً، من غير ملفات animation جاهزة.",
 ["Pose: key frame فيه زاوية كل مفصل","hips و spine و armL: المفاصل","CurrentMove: الحركة الحالية","pauseBetweenMoves: الراحة بين الحركات"],
 ["Play() و PlayNext()","PlayPoses(): الانتقال بين الأوضاع","Blend(): بتستخدم Vector3.LerpUnclamped","Apply(): بتكتب الزوايا في المفاصل"],
 "بيناديه ArenaInteraction و EntranceSequence، وبينادي CrowdController عشان الجمهور يتحمس.",
 [("الحركة معمولة إزاي؟","Key frames: كل حركة مجموعة أوضاع، والكود بيعمل Lerp بينهم."),("رجليه مبتغرقش في الأرض ليه؟","بنحسب أوطى رجل، وبنظبط ارتفاع الوسط عليها.")]),
("ArenaInteraction.cs","بيخلي الحلبة نفسها تتفاعل مع اللمس.","عشان المستخدم يلمس أي جزء ويشوف رد فعل، مش الزراير بس.",
 ["wrestlerZone و ringZone و stageZone: صناديق مش مرئية","ropes: الحبال اللي بتهتز","cardDelay: تأخير فتح الكارت"],
 ["HandleTap(): Raycast يعرف لمسنا إيه","DoWrestlerMove()","OnBell(): الحبال والحكم والجمهور","ShakeRopes()"],
 "ArenaController بيبعتله اللمسة، وهو بينادي المصارع والجمهور والصوت والإضاءة.",
 [("إزاي عرفت المستخدم لمس إيه؟","بقارن hit.collider بكل منطقة."),("الحبال بتهتز إزاي؟","Mathf.Sin سريعة، وقوتها بتقل مع الوقت.")]),
("ChampionAnimator.cs","بيحرّك مجسم John Cena: يظهر بلفّة ويتمايل ويلف مع اللمس.","عشان العرض ميبقاش ثابت، من غير تعديل الصورة نفسها.",
 ["photoPivot: الأب بتاع الصورة","swayDegrees: زاوية التمايل","beatsPerMinute = 140: سرعة الموسيقى"],
 ["OnEnable(): يبدأ الظهور","Celebrate(): لفة كاملة","Update(): التمايل والنبض"],
 "ArenaInteraction بينادي Celebrate لما المستخدم يلمس المجسم.",
 [("ليه الصورة نفسها مبتتحركش؟","لأنها صورة شخص حقيقي، فحرّكنا المجسم بس.")]),
("RefereeController.cs","بيحرّك الحكم: يمشي، ويرفع إيده لما الجرس يرن.","بيدي حياة للحلبة ورد فعل واضح للجرس.",
 ["walkSpeed: سرعة المشي","signalTimeLeft: وقت الإشارة","raise: من 0 لـ 1 لرفع الإيد"],
 ["Signal(): بتبدأ الإشارة","Update(): المشي بـ Mathf.PingPong"],
 "ArenaInteraction بيناديه في OnBell().",
 [("إيه Mathf.PingPong؟","قيمة بتطلع وتنزل بين 0 ورقم، مناسبة للمشي رايح جاي.")]),
]
qa=[
("إيه فكرة المشروع؟","كارت مطبوع، لما الكاميرا تشوفه تظهر عليه حلبة مصارعة 3D تفاعلية."),
("إيه الفرق بين AR و VR؟","AR بيضيف على الواقع، VR بيستبدله."),
("نوع الـ AR إيه؟","Marker-based، لأنه معتمد على Image Target."),
("إيه هو الـ Pose؟","المكان (position) والزاوية (rotation) بالنسبة للكاميرا."),
("إيه اللي بيخلي الـ target قوي؟","تباين عالي وزوايا كتير موزعة ومن غير تكرار."),
("ليه عرض الـ target هو 0.3 متر؟","عشان Vuforia تحسب المسافة والحجم صح. لازم المطبوع يبقى قريب من 30 سم."),
("لو طبعته أصغر؟","هيشتغل، بس Vuforia هتفتكره أبعد من مكانه الحقيقي."),
("إيه إصدار Vuforia و Unity؟","Vuforia 11.4.4 و Unity 6000.6.3f1."),
("إيه ObserverBehaviour؟","الـ component اللي بيبلغنا بحالة الـ target."),
("إيه الفرق بين TRACKED و EXTENDED_TRACKED؟","TRACKED يعني الكارت متشاف دلوقتي. EXTENDED يعني مش متشاف بس المكان متوقع. إحنا بنظهر في TRACKED بس."),
("إيه الفرق بين Awake و Start و Update؟","Awake أول واحدة، Start قبل أول frame، Update كل frame."),
("إيه Time.deltaTime؟","وقت آخر frame. بنضرب فيه عشان السرعة تبقى ثابتة على كل الأجهزة."),
("إيه الفرق بين localPosition و position؟","local بالنسبة للـ parent، والتاني بالنسبة للعالم."),
("ليه استخدمت Prefab أو Script يبني المشهد؟","Editor script بيبني المشهد بضغطة، فالنتيجة ثابتة وسهل نعدلها."),
("إيه الـ Render Pipeline؟","Built-in Render Pipeline."),
("إيه هو الـ Shader؟","برنامج صغير على الـ GPU بيحدد لون كل pixel."),
("إيه الـ Material؟","Shader ومعاه قيمه، زي اللون والـ texture."),
("إيه GPU Instancing؟","رسم نسخ كتير من نفس الـ mesh في draw call واحد."),
("ليه John Cena صورة والمصارع اللي بيتحرك شخصية تانية؟","John Cena شخص حقيقي، فاستخدمنا صورة مرخصة Creative Commons كمجسم. والحركة عملناها بشخصية أصلية اسمها NILE FALCON."),
("إيه الـ Input System؟","النظام الجديد لقراءة الماوس واللمس، و Vuforia 11 محتاجاه."),
("إيه IL2CPP؟","بيحوّل كود C# لـ C++ عشان الأداء ودعم ARM64."),
("ليه ARM64؟","معالجات الموبايلات الحديثة و Google Play بيطلبها."),
("التطبيق محتاج إنترنت؟","التعرف على الصورة بيحصل على الجهاز، بس Vuforia ممكن تحتاج نت للتحقق من الـ license."),
("إيه أصعب مشكلة قابلتكم؟","نسخة Input System قديمة كانت بتطلع compiler errors مع Unity 6، وحلناها بتحديثها لـ 1.20."),
("لو عندكم وقت زيادة هتضيفوا إيه؟","أكتر من target، أو حركات أكتر للمصارع، أو عرض مشترك بين موبايلين."),
]
speech="السلام عليكم يا دكتور. المشروع اسمه John Cena AR، وهو تطبيق Augmented Reality معمول بـ Unity و Vuforia Engine. الفكرة إن معايا كارت مطبوع عادي، ولما أوجّه الكاميرا عليه، Vuforia بتتعرف على الصورة وتحسب مكانها وزاويتها. ساعتها بتظهر حلبة مصارعة كاملة فوق الكارت: ring وجمهور وشاشات LED وإضاءة متحركة. أول 8 ثواني فيها entrance sequence معمول بـ Coroutine: ضلمة، وبعدين spotlights ودخان، وبعدين الاسم والشرار، وبعدين الـ confetti والجرس. وفي الحلبة مصارع 3D أصلي اسمه NILE FALCON بيعمل backflip ويحتفل. بعد كده المستخدم يقدر يكبّر ويلف ويتحكم في الصوت والإضاءة، ولو داس على عرض البطل تظهر معلومات عنه باستخدام Raycasting. كل الحلبة child للـ ImageTarget، عشان كده بتتحرك مع الكارت، ولو الكارت اختفى كل حاجة بتختفي. والكود متقسم على 12 script، كل واحد ليه مسؤولية واحدة. شكراً، وجاهز لأي سؤال."
demo=["اطبع AR_JohnCena_Target.png بعرض 30 سم تقريباً على ورق مطفي (مش لامع)، أو اعرضه على شاشة تانية.","افتح المشروع في Unity وبعدين المشهد ARJohnCenaScene، ودوس Play.","ورّي رسالة Point your camera at the John Cena target قبل ما تظهر الكارت.","حط الكارت قدام الكاميرا على بعد 40 لـ 60 سم في إضاءة كويسة.","سيب الـ 8 ثواني تعدي من غير كلام.","لف الكارت بالراحة، عشان الدكتور يشوف إن الحلبة لازقة فيه.","دوس ACTION كذا مرة: المصارع يعمل backflip وعضلات ونط.","المس الجمهور والمسرح والحلبة، وشوف رد فعل كل جزء.","دوس Ring Bell، وبعدين Cheer، وبعدين Lights.","جرّب Size + و Size -، واسحب بالماوس عشان تلف، وبعدين Reset View.","دوس على John Cena عشان كارت المعلومات يفتح، وبعدين اقفله.","غطّي الكارت: كل حاجة تختفي. اكشفه بسرعة: ترجع من غير ما الدخول يتعاد.","خطة بديلة من غير كاميرا: شغّل JohnCenaAR_Demo.mp4، وقول إنه عرض بكارت افتراضي."]
rev=[("AR","رقمي فوق الواقع"),("Vuforia","بتتعرف على الصورة وتدي الـ Pose"),("Image Target","صورة بـ features كتير"),("Database","XML + DAT جوه التطبيق"),("License Key","بيشغّل Vuforia، وسري"),("ArenaRoot","child للـ ImageTarget = بتتحرك معاه"),("TRACKED","الكارت متشاف = اظهر"),("Grace time","0.5 ثانية قبل الإخفاء"),("Coroutine","yield return، مش Thread"),("Timeline","8 ثواني: ضلمة، نور، اسم، قمة، جرس"),("WrestlerAnimator","Key frames + Lerp بين الأوضاع"),("Particles","Local space = لازقة في الكارت"),("AudioSource","السماعة، والـ Clip هو الملف"),("Raycast","خط من الكاميرا للـ Collider"),("onClick","AddListener في UIController"),("Clamp","الحجم من 0.5 لـ 2"),("Mathf.Sin","حركة الجمهور والكشافات"),("Instancing","جمهور كتير، draw calls قليلة"),("Lights","3 Spot lights + 1 Directional light"),("APK","C# → IL2CPP → C++ → ARM64 → Gradle"),("Versions","Unity 6000.6.3f1, Vuforia 11.4.4")]
E=html.escape
def li(x):return ''.join(f'<li>{E(i)}</li>' for i in x)
def code(x):
    r=''
    for i in x:
        a,s,b=i.partition(': ');r+=f'<li><bdi class=c>{E(a)}</bdi>{" — "+E(b) if s else ""}</li>'
    return r
B=['''<section class=cover><div class=k>AUGMENTED REALITY PROJECT</div><h1 dir=ltr>JOHN CENA <b>AR</b></h1><p>دليل المناقشة الفردية</p><p dir=ltr class=s>Unity 6000.6.3f1 &nbsp;•&nbsp; Vuforia Engine 11.4.4 &nbsp;•&nbsp; Team Drone</p><img src="cover.png"><ol class=toc><li>المفاهيم الأساسية (18)</li><li>رسم معمارية المشروع</li><li>شرح الـ 12 script</li><li>25 سؤال وإجابة</li><li>كلام التقديم (60 ثانية)</li><li>خطوات العرض العملي</li><li>ورقة المراجعة الأخيرة</li></ol></section>''']
B.append('<section><h2>1. المفاهيم الأساسية</h2>'+''.join(f'<div class=q><h3 dir=ltr>{i}. {E(a)}</h3><p>{E(b)}</p></div>' for i,(a,b) in enumerate(concepts,1))+'</section>')
bx=lambda t,s,c='':f'<div class="bx {c}"><b>{t}</b><span>{s}</span></div>'
B.append('<section><h2>2. معمارية المشروع</h2><div class=ar dir=ltr>'+bx('Printed card + Camera','real world','g')+'<i>▼</i>'+bx('Vuforia Engine','ARCamera + JohnCenaDB + ImageTarget','b')+'<i>▼ OnTargetStatusChanged</i>'+bx('ARTrackingController','found / lost','r')+'<i>▼</i><div class=row>'+bx('EntranceSequence','8 s Coroutine')+bx('ArenaController','size, rotate, input')+bx('UIController','buttons, status')+'</div><i>▼</i><div class=row>'+bx('ArenaLighting','lights, LEDs')+bx('ArenaAudioManager','4 sound groups')+bx('CrowdController','audience')+bx('ChampionInfo','facts')+'</div><i>▼</i><div class=row>'+bx('ArenaInteraction','touch, raycast','b')+bx('WrestlerAnimator','NILE FALCON moves','g')+bx('ChampionAnimator','display motion')+bx('RefereeController','referee')+'</div><i>▼</i>'+bx('ArenaRoot (child of ImageTarget)','ring, champion, audience, stage, lights, particles, audio','g')+'</div><p>اقرأ الرسم من فوق لتحت: الكاميرا بتشوف الكارت، Vuforia بتبلّغ ARTrackingController، وهو بيشغّل باقي الـ scripts، وهم بيتحكموا في الحاجات اللي جوه ArenaRoot.</p></section>')
B.append('<section><h2>3. شرح الـ Scripts</h2>'+''.join(f'<div class=sc><h3 dir=ltr>{n}</h3><p><b>بيعمل إيه؟</b> {E(w)}</p><p><b>محتاجينه ليه؟</b> {E(y)}</p><div class=two><div><b>أهم المتغيرات</b><ul>{code(v)}</ul></div><div><b>أهم الـ functions</b><ul>{code(f)}</ul></div></div><p><b>بيتواصل مع مين؟</b> {E(c)}</p><div class=pq><b>أسئلة متوقعة</b>'+''.join(f'<p>س: {E(a)}<br>ج: {E(b)}</p>' for a,b in q)+'</div></div>' for n,w,y,v,f,c,q in scripts)+'</section>')
B.append('<section><h2>4. 25 سؤال وإجابة</h2>'+''.join(f'<div class=qa><b>{i}. {E(a)}</b><br>{E(b)}</div>' for i,(a,b) in enumerate(qa,1))+'</section>')
B.append(f'<section><h2>5. كلام التقديم (60 ثانية)</h2><div class=sp>{E(speech)}</div><h2 class=in>6. خطوات العرض العملي</h2><ol class=demo>{li(demo)}</ol></section>')
B.append('<section><h2>7. ورقة المراجعة الأخيرة</h2><table>'+''.join(f'<tr><td dir=ltr>{E(a)}</td><td><bdi>{E(b)}</bdi></td></tr>' for a,b in rev)+'</table><p class=tip>لو سؤال مش عارفه: قول الجزء اللي متأكد منه، وبعدين افتح الـ script وورّي الـ function. متخمنش.</p></section>')
CSS='''@page{size:A4;margin:14mm 14mm}*{box-sizing:border-box}body{font:12.5px/1.75 "Segoe UI",Tahoma,sans-serif;color:#1a2238;margin:0;-webkit-print-color-adjust:exact}section{break-before:page}section:first-child{break-before:auto}
.cover{background:#080d20;color:#fff;height:266mm;padding:22mm 16mm;border-radius:4mm}.cover h1{font:52px Impact;margin:4px 0;text-align:right;letter-spacing:1px}.cover h1 b{color:#ffc438;font-weight:400}.k{color:#ff4458;letter-spacing:4px;font-weight:700;direction:ltr;text-align:right}.cover p{font-size:22px;margin:4px 0}.cover .s{font-size:13px;color:#aab8dc;text-align:right}.cover img{width:100%;border-radius:3mm;margin:8mm 0}.toc{columns:2;font-size:14px;color:#dbe4ff}
h2{font-size:22px;color:#fff;background:#0b1433;border-right:7px solid #d6182c;padding:6px 14px;margin:0 0 12px;break-after:avoid}h2.in{margin-top:20px}h3{margin:0 0 2px;font-size:14.5px;color:#1048b8;break-after:avoid}h3[dir=ltr]{text-align:right}p{margin:2px 0 6px}
.q,.qa{break-inside:avoid;border-bottom:1px solid #dde3f0;padding:6px 0}.sc{break-inside:avoid;border:1px solid #cfd8ec;border-top:4px solid #ffc438;border-radius:6px;padding:10px 14px;margin-bottom:12px}.sc h3{font:bold 16px Consolas}.two{display:grid;grid-template-columns:1fr 1fr;gap:14px}ul,ol{margin:2px 0 6px;padding-right:20px;padding-left:0}.c{font-family:Consolas;color:#a3122a;font-size:12px}.pq{background:#f2f5fc;padding:6px 12px;border-radius:5px}.pq p{margin:3px 0}
.sp{background:#f2f5fc;border-right:5px solid #ffc438;padding:14px 18px;font-size:14.5px;line-height:2}.demo li{margin-bottom:4px}
.ar{text-align:center;margin:12px 0 18px}.ar i{display:block;font-style:normal;color:#5b6a8c;font-size:12px;margin:4px}.bx{border:2px solid #0b1433;border-radius:7px;padding:9px 10px;display:inline-block;min-width:150px;background:#fff}.bx span{display:block;font-size:11px;color:#55617f}.bx.g{border-color:#d99a10;background:#fff8e6}.bx.b{border-color:#1660eb;background:#eef4ff}.bx.r{border-color:#d6182c;background:#fff0f2}.row{display:flex;gap:10px;justify-content:center}.row .bx{flex:1;min-width:0}
table{width:100%;border-collapse:collapse;font-size:13px}td{border:1px solid #cfd8ec;padding:5px 10px}td:first-child{width:28%;font-weight:700;background:#0b1433;color:#ffc438;text-align:center}.tip{margin-top:12px;background:#fff8e6;border-right:5px solid #ffc438;padding:8px 14px}'''
open(sys.argv[1],'w',encoding='utf-8').write(f'<!doctype html><html lang=ar dir=rtl><meta charset=utf-8><title>JohnCenaAR Defense Guide</title><style>{CSS}</style><body>{"".join(B)}</body></html>')
print(len(concepts),len(scripts),len(qa),len(rev))
