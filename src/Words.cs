namespace Lakeside
{
    internal static class Words
    {
        internal static string T(string zh)
        {
            switch (zh)
            {
                // 名称与时令
                case "湖畔白猫": return Lang.Pick(zh,"湖畔白貓","White cat","白猫","흰 고양이","Gato");
                case "隐藏": return Lang.Pick(zh,"隱藏","Hide","非表示","숨김","Ocultar");
                case "静坐": return Lang.Pick(zh,"靜坐","Sit","座る","앉기","Quieto");
                case "悠闲": return Lang.Pick(zh,"悠閒","Calm","のんびり","느긋함","Calma");
                case "活泼": return Lang.Pick(zh,"活潑","Play","遊ぶ","활발함","Jugar");
                case "南半球季节": return Lang.Pick(zh,"南半球季節","Southern Hemisphere","南半球の季節","남반구 계절","Hemisferio sur");
                case "自动模式和月历预览都将按南半球季节显示": return Lang.Pick(zh,"自動模式和月曆預覽都將按照南半球季節顯示","Shift automatic seasons and calendar previews by six months","自動表示とカレンダーの季節を半年ずらします","자동 모드와 달력 미리보기의 계절을 6개월 이동합니다","Desplaza seis meses las estaciones del modo automático y del calendario");
                case "猫见四季": return Lang.Pick(zh, "貓見四季", "PurrSeasons", "PurrSeasons", "PurrSeasons", "PurrSeasons");
                case "初芽": return Lang.Pick(zh, "初芽", "Buds", "芽吹き", "새싹", "Brotes");
                case "春樱": return Lang.Pick(zh, "春櫻", "Bloom", "桜", "벚꽃", "Cerezo");
                case "夏蝉": return Lang.Pick(zh, "夏蟬", "Cicadas", "蝉", "매미", "Cigarra");
                case "秋枫": return Lang.Pick(zh, "秋楓", "Maples", "紅葉", "단풍", "Arces");
                case "落叶": return Lang.Pick(zh, "落葉", "Leaves", "落ち葉", "낙엽", "Hojas");
                case "冬雪": return Lang.Pick(zh, "冬雪", "Snow", "雪景色", "눈꽃", "Nieve");
                case "风暖枝头，燕归湖上": return Lang.Pick(zh, "風暖枝頭，燕歸湖上", "Swallows ride the warm breeze", "風ぬるみ、湖に燕が帰る", "따스한 바람에 제비가 돌아온다", "Vuelven las golondrinas");
                case "花开满树，春水初生": return Lang.Pick(zh, "花開滿樹，春水初生", "Pink blooms, rising waters", "桜満ち、春の水きらめく", "꽃이 만발하고 봄물이 오른다", "Florece el árbol, sube el lago");
                case "绿阴深处，一树蝉鸣": return Lang.Pick(zh, "綠蔭深處，一樹蟬鳴", "Cicadas sing in deep shade", "木陰の奥に、蝉しぐれ", "짙은 그늘에 매미 소리 가득", "Cigarras bajo la sombra");
                case "夕照染枫，秋水含光": return Lang.Pick(zh, "夕照染楓，秋水含光", "Red maples, a lake of gold", "夕映えの紅葉、水面に光る", "노을에 물든 단풍, 빛나는 호수", "Arces rojos, lago de oro");
                case "风吹叶落，远山向晚": return Lang.Pick(zh, "風吹葉落，遠山向晚", "Leaves fall, the hills fade", "葉は舞い、遠い山に暮色", "낙엽이 지고 먼 산에 저녁이 든다", "Caen hojas, se apaga el monte");
                case "平安夜，湖边灯火暖": return Lang.Pick(zh, "平安夜，湖邊燈火暖", "Christmas Eve, warm lights on the lake", "聖夜、湖辺に灯り", "크리스마스이브, 호숫가 불빛", "Nochebuena junto al lago");
                case "圣诞雪，猫围红围巾": return Lang.Pick(zh, "聖誕雪，貓圍紅圍巾", "Christmas snow, a cat in a red scarf", "聖誕の雪、赤いマフラーの猫", "크리스마스 눈, 빨간 목도리의 고양이", "Navidad, gato de bufanda roja");
                case "新年始，湖光又一春": return Lang.Pick(zh, "新年始，湖光又一春", "A new year, spring on the lake again", "新年、湖にまた春", "새해, 호수에 다시 봄", "Año nuevo junto al lago");
                case "检查更新": return Lang.Pick(zh, "檢查更新", "Check for updates", "更新を確認", "업데이트 확인", "Buscar actualizaciones");
                case "复制诊断信息": return Lang.Pick(zh, "複製診斷資訊", "Copy diagnostics", "診断情報をコピー", "진단 정보 복사", "Copiar diagnóstico");
                case "诊断信息已复制，可粘贴到反馈中。": return Lang.Pick(zh, "診斷資訊已複製，可貼到回饋中。", "Diagnostics copied; paste them into your report.", "診断情報をコピーしました。", "진단 정보가 복사되었습니다.", "Diagnóstico copiado.");
                case "欢迎来到湖边。按 W 把风景设为壁纸，之后双击系统托盘里的白猫图标就能找回控制窗口。按 C 看月历，按 L 放自己的音乐，右键托盘图标可以停用壁纸或退出。": return Lang.Pick(zh,
                    "歡迎來到湖邊。按 W 把風景設為桌布，之後雙擊系統匣裡的白貓圖示就能找回控制視窗。按 C 看月曆，按 L 放自己的音樂，右鍵系統匣圖示可以停用桌布或結束。",
                    "Welcome to the lakeside. Press W to set the scene as your wallpaper; afterwards, double-click the white-cat tray icon to bring back the controls. Press C for the calendar, L for your music, and right-click the tray icon to turn the wallpaper off or quit.",
                    "湖畔へようこそ。Wキーで壁紙に設定できます。以後はトレイの白猫アイコンをダブルクリックすると操作画面が戻ります。Cで暦、Lで音楽、トレイアイコンの右クリックで壁紙の停止や終了ができます。",
                    "호숫가에 오신 것을 환영합니다. W를 누르면 배경화면으로 설정됩니다. 이후에는 트레이의 흰 고양이 아이콘을 두 번 클릭하면 조작 창이 돌아옵니다. C는 달력, L은 음악, 트레이 아이콘 우클릭으로 배경화면을 끄거나 종료할 수 있습니다.",
                    "Bienvenido al lago. Pulsa W para poner la escena como fondo; después, haz doble clic en el icono del gato blanco de la bandeja para recuperar los controles. Pulsa C para el calendario, L para tu música, y clic derecho en el icono para desactivar el fondo o salir.");
                case "一湖暮色，雪落无声": return Lang.Pick(zh, "一湖暮色，雪落無聲", "Dusk settles, snow falls soft", "夕暮れの湖、雪は音もなく", "해 질 녘 호수에 소리 없는 눈", "Cae la tarde, nieva en calma");

                // 主界面及快捷键
                case "自动": return Lang.Pick(zh, "自動", "Auto", "自動", "자동", "Auto");
                case "暂停": return Lang.Pick(zh, "暫停", "Pause", "一時停止", "정지", "Pausa");
                case "轮播": return Lang.Pick(zh, "輪播", "Tour", "巡る", "순환", "Ciclo");
                case "已暂停": return Lang.Pick(zh, "已暫停", "Paused", "一時停止中", "일시 정지됨", "En pausa");
                case "跟随电脑日期 (A)": return Lang.Pick(zh, "依電腦日期切換 (A)", "Follow the system date (A)", "パソコンの日付に合わせる (A)", "시스템 날짜에 맞추기 (A)", "Usar la fecha del sistema (A)");
                case "停留在当前场景 (空格)": return Lang.Pick(zh, "停留在目前景色（空白鍵）", "Stay on this scene (Space)", "この景色で止める（スペース）", "현재 풍경에서 멈추기 (스페이스바)", "Mantener esta escena (Espacio)");
                case "一分钟轮播四季 (空格)": return Lang.Pick(zh, "一分鐘看遍四季（空白鍵）", "Tour all four seasons in one minute (Space)", "1分で四季を巡る（スペース）", "1분 동안 사계절 둘러보기 (스페이스바)", "Recorrer las cuatro estaciones en un minuto (Espacio)");
                case "预览": return Lang.Pick(zh, "預覽", "Preview", "プレビュー", "미리 보기", "Vista previa");
                case "点开月历 · 拖动可调整位置": return Lang.Pick(zh, "按一下開啟月曆，拖曳可移動時鐘", "Click for calendar · Drag to move", "クリックでカレンダー、ドラッグで移動", "클릭하여 달력 열기 · 드래그하여 이동", "Clic para ver el calendario · Arrastra para mover");
                case "月历": return Lang.Pick(zh, "月曆", "Calendar", "暦", "달력", "Calendario");
                case "月历与节气 (C)": return Lang.Pick(zh, "月曆與節氣 (C)", "Calendar (C)", "カレンダー (C)", "달력 (C)", "Calendario (C)");
                case "音乐": return Lang.Pick(zh, "音樂", "Music", "音楽", "음악", "Música");
                case "我的音乐 (L)": return Lang.Pick(zh, "我的音樂 (L)", "My music (L)", "マイミュージック (L)", "내 음악 (L)", "Mi música (L)");
                case "置顶小窗 (P)": return Lang.Pick(zh, "置頂小視窗 (P)", "Always-on-top mini window (P)", "ミニウィンドウを最前面に表示 (P)", "작은 창을 항상 위에 표시 (P)", "Miniventana siempre visible (P)");
                case "恢复窗口 (P)": return Lang.Pick(zh, "還原視窗 (P)", "Restore window (P)", "元のウィンドウに戻す (P)", "창 복원 (P)", "Restaurar ventana (P)");
                case "恢复窗口": return Lang.Pick(zh, "還原視窗", "Restore window", "元のウィンドウに戻す", "창 복원", "Restaurar ventana");
                case "最小化": return Lang.Pick(zh, "最小化", "Minimize", "最小化", "최소화", "Minimizar");
                case "全屏赏景 (F11)": return Lang.Pick(zh, "全螢幕賞景 (F11)", "Full screen (F11)", "全画面表示 (F11)", "전체 화면 (F11)", "Pantalla completa (F11)");
                case "退出全屏 (Esc)": return Lang.Pick(zh, "離開全螢幕 (Esc)", "Exit full screen (Esc)", "全画面表示を終了 (Esc)", "전체 화면 종료 (Esc)", "Salir de pantalla completa (Esc)");
                case "关闭": return Lang.Pick(zh, "關閉", "Close", "閉じる", "닫기", "Cerrar");
                case "收起": return Lang.Pick(zh, "收合", "Collapse", "折りたたむ", "접기", "Contraer");
                case "启用": return Lang.Pick(zh, "啟用", "Enable", "有効にする", "사용", "Activar");
                case "开启": return Lang.Pick(zh, "開啟", "Enable", "オンにする", "켜기", "Activar");
                case "开": return Lang.Pick(zh, "開", "On", "オン", "켬", "Sí");
                case "关": return Lang.Pick(zh, "關", "Off", "オフ", "끔", "No");

                // 画面设置
                case "画面与声音": return Lang.Pick(zh, "畫面與聲音", "Display & sound", "画面と音", "화면 및 소리", "Imagen y sonido");
                case "时钟归位": return Lang.Pick(zh, "時鐘歸位", "Reset clock", "時計を戻す", "시계 초기화", "Restaurar");
                case "恢复默认的时钟位置": return Lang.Pick(zh, "還原時鐘的預設位置", "Reset clock position", "時計を元の位置に戻す", "시계를 원래 위치로 이동", "Restablecer la posición del reloj");
                case "拖动时钟调整位置，单击时钟打开月历": return Lang.Pick(zh, "拖曳可移動時鐘，按一下可開啟月曆", "Drag the clock to move it. Click for calendar.", "時計はドラッグで移動、クリックで暦を表示", "시계를 끌어 옮기고 클릭해서 달력을 여세요", "Arrastra el reloj o haz clic para ver el mes");
                case "光线": return Lang.Pick(zh, "光線", "Light", "光", "빛", "Luz");
                case "跟随": return Lang.Pick(zh, "跟隨", "Auto", "自動", "자동", "Auto");
                case "清晨": return Lang.Pick(zh, "清晨", "Dawn", "朝", "새벽", "Alba");
                case "白昼": return Lang.Pick(zh, "白晝", "Day", "昼", "낮", "Día");
                case "黄昏": return Lang.Pick(zh, "黃昏", "Dusk", "夕方", "저녁", "Ocaso");
                case "夜晚": return Lang.Pick(zh, "夜晚", "Night", "夜", "밤", "Noche");
                case "天气": return Lang.Pick(zh, "天氣", "Weather", "天気", "날씨", "Tiempo");
                case "晴朗": return Lang.Pick(zh, "晴朗", "Clear", "晴れ", "맑음", "Sol");
                case "细雨": return Lang.Pick(zh, "細雨", "Drizzle", "小雨", "이슬비", "Lluvia");
                case "薄雾": return Lang.Pick(zh, "薄霧", "Mist", "薄霧", "안개", "Bruma");
                case "飘雪": return Lang.Pick(zh, "飄雪", "Snow", "雪", "눈", "Nieve");
                case "时钟": return Lang.Pick(zh, "時鐘", "Clock", "時計", "시계", "Reloj");
                case "诗句": return Lang.Pick(zh, "詩句", "Verse", "詩", "시구", "Versos");
                case "动效": return Lang.Pick(zh, "動態效果", "Motion", "動き", "움직임", "Animación");
                case "节能": return Lang.Pick(zh, "省電", "Eco", "省電力", "절전", "Ahorro");
                case "置顶": return Lang.Pick(zh, "置頂", "On top", "最前面", "항상 위", "Fijar");
                case "自启": return Lang.Pick(zh, "自動啟動", "Autostart", "自動起動", "자동 시작", "Al iniciar");
                case "显示时钟": return Lang.Pick(zh, "顯示時鐘", "Show clock", "時計を表示", "시계 표시", "Ver reloj");
                case "环境特效": return Lang.Pick(zh, "環境特效", "Effects", "自然の演出", "자연 효과", "Efectos");
                case "窗口置顶": return Lang.Pick(zh, "視窗置頂", "Stay on top", "常に手前に", "항상 위에", "Fijar encima");
                case "季节诗句": return Lang.Pick(zh, "四季詩句", "Verse", "季節の詩", "계절 시구", "Versos");
                case "节能模式": return Lang.Pick(zh, "省電模式", "Eco mode", "省電力", "절전 모드", "Modo eco");
                case "降低动画帧率和粒子密度": return Lang.Pick(zh, "降低畫面更新率與粒子密度", "Reduce frame rate and particle count", "フレームレートと粒子の数を減らす", "프레임 속도와 입자 수 줄이기", "Reducir los fotogramas por segundo y las partículas");
                case "登录时启动": return Lang.Pick(zh, "登入時啟動", "At sign-in", "ログイン時", "로그인 시", "Al iniciar");
                case "下次登录 Windows 时自动开启动态壁纸": return Lang.Pick(zh, "下次登入 Windows 時自動套用動態桌布", "Start the live wallpaper next time you sign in to Windows", "次に Windows にログインしたときに動く壁紙を自動で表示", "다음에 Windows에 로그인하면 라이브 배경 화면 자동 시작", "Activar el fondo animado al iniciar sesión en Windows");
                case "无法更新登录启动设置": return Lang.Pick(zh, "無法更新登入時啟動的設定", "Could not change the startup setting.", "ログイン時の起動設定を変更できませんでした。", "로그인 시 시작 설정을 변경하지 못했습니다.", "No se pudo cambiar el inicio automático.");
                case "随系统": return Lang.Pick(zh, "跟隨系統", "System default", "システム設定", "시스템 기본값", "Del sistema");
                case "语言": return Lang.Pick(zh, "語言", "Language", "言語", "언어", "Idioma");
                case "下次启动生效": return Lang.Pick(zh, "下次啟動時生效", "Applies on restart", "次回起動時に反映", "다음 실행 시 적용", "Al reiniciar");
                case "切换语言并重新打开？": return Lang.Pick(zh, "切換語言並重新開啟？", "Change language and reopen the app?", "言語を切り替えてアプリを再起動しますか？", "언어를 변경하고 앱을 다시 시작할까요?", "¿Cambiar de idioma y volver a abrir la aplicación?");

                // 壁纸和系统托盘
                case "壁纸未启用，原桌面已保留。": return Lang.Pick(zh,"桌布未啟用，原有桌面已保留。","Wallpaper could not start. Your desktop is unchanged.","壁紙を起動できません。デスクトップは変更されていません。","배경을 시작할 수 없어 원래 바탕 화면을 유지했습니다.","No se pudo activar el fondo. Tu escritorio no ha cambiado.");
                case "设为壁纸": return Lang.Pick(zh, "設為桌布", "Set wallpaper", "壁紙に設定", "배경 설정", "Usar fondo");
                case "已设壁纸": return Lang.Pick(zh, "已設為桌布", "Applied", "設定済み", "설정됨", "Aplicado");
                case "停用壁纸": return Lang.Pick(zh, "停用桌布", "Stop wallpaper", "壁紙を停止", "배경 끄기", "Quitar fondo");
                case "开启壁纸": return Lang.Pick(zh, "啟用桌布", "Start wallpaper", "壁紙を開始", "배경 켜기", "Activar fondo");
                case "设为动态壁纸，双击托盘图标返回 (W)": return Lang.Pick(zh, "設為動態桌布，按兩下系統匣圖示返回 (W)", "Set as live wallpaper. Double-click the tray icon to return (W)", "動く壁紙に設定。トレイのアイコンをダブルクリックして戻る (W)", "라이브 배경으로 설정합니다. 돌아오려면 트레이 아이콘을 두 번 클릭하세요 (W)", "Usar como fondo animado. Haz doble clic en el icono de la bandeja para volver (W)");
                case "收起到托盘": return Lang.Pick(zh, "縮到系統匣", "Hide in tray", "トレイにしまう", "트레이로 숨기기", "Ocultar en la bandeja");
                case "打开控制窗口": return Lang.Pick(zh, "開啟控制視窗", "Open controls", "操作画面を開く", "제어 창 열기", "Abrir controles");
                case "退出": return Lang.Pick(zh, "結束", "Quit", "終了", "종료", "Salir");
                case "壁纸模式已开启": return Lang.Pick(zh, "已啟用動態桌布", "Live wallpaper is on", "動く壁紙を開始しました", "라이브 배경 화면이 켜졌습니다", "Fondo animado activado");
                case "双击托盘图标打开控制窗口，右键可以停用壁纸或退出。": return Lang.Pick(zh, "按兩下系統匣圖示開啟控制視窗。按右鍵可停用桌布或結束程式。", "Double-click the tray icon to open controls. Right-click to stop the wallpaper or quit.", "トレイのアイコンをダブルクリックすると操作画面が開きます。右クリックで壁紙の停止やアプリの終了ができます。", "트레이 아이콘을 두 번 클릭하면 제어 창이 열립니다. 마우스 오른쪽 버튼을 클릭하면 배경을 끄거나 앱을 종료할 수 있습니다.", "Haz doble clic en el icono de la bandeja para abrir los controles. Haz clic derecho para desactivar el fondo o salir.");
                case "暂时无法开启动态壁纸，原桌面已保留。请确认资源管理器正常运行后重试。": return Lang.Pick(zh, "暫時無法啟用動態桌布。原有桌面已保留。請確認檔案總管正常執行後再試一次。", "Could not start the live wallpaper. Your desktop is unchanged. Check that Windows Explorer is running and try again.", "動く壁紙を開始できませんでした。デスクトップは元のままです。エクスプローラーが動作していることを確認してから、もう一度お試しください。", "라이브 배경을 켤 수 없어 기존 바탕 화면을 유지했습니다. Windows 탐색기가 실행 중인지 확인하고 다시 시도하세요.", "No se pudo activar el fondo animado. El escritorio sigue igual. Comprueba que el Explorador de Windows esté en ejecución y vuelve a intentarlo.");
                case "桌面图层发生变化，已返回窗口模式。": return Lang.Pick(zh, "桌面圖層已變更，已切回視窗模式。", "The desktop layout changed. The app has returned to window mode.", "デスクトップの構成が変わったため、ウィンドウ表示に戻りました。", "바탕 화면 구성이 변경되어 창 모드로 돌아왔습니다.", "Cambió la disposición del escritorio. Se ha vuelto al modo de ventana.");
                case "未找到资源管理器桌面": return Lang.Pick(zh, "找不到檔案總管的桌面", "Windows desktop not found", "Windows のデスクトップが見つかりません", "Windows 바탕 화면을 찾을 수 없습니다", "No se encontró el escritorio de Windows");
                case "未找到独立的壁纸图层": return Lang.Pick(zh, "找不到獨立的桌布圖層", "No separate wallpaper layer found", "独立した壁紙レイヤーが見つかりません", "별도의 배경 화면 레이어를 찾을 수 없습니다", "No se encontró una capa independiente para el fondo");
                case "桌面图层不可用": return Lang.Pick(zh, "桌面圖層無法使用", "Desktop layer unavailable", "デスクトップのレイヤーを使用できません", "바탕 화면 레이어를 사용할 수 없습니다", "La capa del escritorio no está disponible");
                case "无法设置壁纸位置": return Lang.Pick(zh, "無法設定桌布位置", "Could not position the wallpaper", "壁紙の位置を設定できません", "배경 화면 위치를 설정할 수 없습니다", "No se pudo colocar el fondo");
                case "无法确认桌面图标位于壁纸上方": return Lang.Pick(zh, "無法確認桌面圖示是否位於桌布上方", "Could not verify that desktop icons are above the wallpaper", "デスクトップのアイコンが壁紙の手前にあるか確認できません", "바탕 화면 아이콘이 배경 위에 있는지 확인할 수 없습니다", "No se pudo comprobar si los iconos del escritorio están encima del fondo");

                // 音乐和环境音
                case "我的音乐": return Lang.Pick(zh, "我的音樂", "My music", "マイミュージック", "내 음악", "Mi música");
                case "正在播放": return Lang.Pick(zh, "正在播放", "Now playing", "再生中", "재생 중", "En reproducción");
                case "播放或暂停": return Lang.Pick(zh, "播放或暫停", "Play or pause", "再生・一時停止", "재생 또는 일시 정지", "Reproducir o pausar");
                case "上一首": return Lang.Pick(zh, "上一首", "Previous track", "前の曲", "이전 곡", "Pista anterior");
                case "下一首": return Lang.Pick(zh, "下一首", "Next track", "次の曲", "다음 곡", "Pista siguiente");
                case "调节音量": return Lang.Pick(zh, "調整音量", "Adjust volume", "音量を調整", "볼륨 조절", "Ajustar volumen");
                case "环境音": return Lang.Pick(zh, "環境音", "Ambience", "環境音", "자연의 소리", "Sonido ambiental");
                case "环境音量": return Lang.Pick(zh, "環境音量", "Ambient volume", "環境音の音量", "자연의 소리 볼륨", "Volumen ambiental");
                case "春鸟": return Lang.Pick(zh, "春鳥", "Birdsong", "春の鳥", "봄 새소리", "Canto de aves");
                case "蝉鸣": return Lang.Pick(zh, "蟬鳴", "Cicadas", "蝉の声", "매미 소리", "Cigarras");
                case "秋叶": return Lang.Pick(zh, "秋葉", "Autumn leaves", "秋の葉音", "낙엽 소리", "Hojas de otoño");
                case "冬铃": return Lang.Pick(zh, "冬鈴", "Winter chimes", "冬の鈴", "겨울 종소리", "Campanillas");
                case "风吹林叶": return Lang.Pick(zh, "風吹林葉", "Rustling leaves", "葉擦れ", "잎사귀 소리", "Murmullo de hojas");
                case "风与铃声": return Lang.Pick(zh, "風與鈴聲", "Wind and chimes", "風と鈴", "바람과 종소리", "Viento y campanas");
                case "切换环境音": return Lang.Pick(zh, "切換環境音", "Toggle ambient sounds", "環境音のオン・オフ", "자연의 소리 켜기/끄기", "Alternar sonido ambiental");
                case "开启环境音": return Lang.Pick(zh, "開啟環境音", "Enable ambient sounds", "環境音をオンにする", "자연의 소리 켜기", "Activar sonido ambiental");
                case "关闭环境音": return Lang.Pick(zh, "關閉環境音", "Mute ambient sounds", "環境音をオフにする", "자연의 소리 끄기", "Silenciar sonido ambiental");
                case "开启环境音 (M)": return Lang.Pick(zh, "開啟環境音 (M)", "Enable ambient sounds (M)", "環境音をオンにする (M)", "자연의 소리 켜기 (M)", "Activar sonido ambiental (M)");
                case "关闭环境音 (M)": return Lang.Pick(zh, "關閉環境音 (M)", "Mute ambient sounds (M)", "環境音をオフにする (M)", "자연의 소리 끄기 (M)", "Silenciar sonido ambiental (M)");
                case "暂时无法播放，请检查声音输出后重试": return Lang.Pick(zh, "暫時無法播放。請檢查音訊輸出後再試一次。", "Playback failed. Check your audio output and try again.", "再生できません。音声出力を確認してから、もう一度お試しください。", "재생할 수 없습니다. 오디오 출력을 확인하고 다시 시도하세요.", "No se pudo reproducir el sonido. Comprueba la salida de audio e inténtalo de nuevo.");
                case "请检查声音输出设备": return Lang.Pick(zh, "請檢查音訊輸出裝置", "Check audio output", "音声出力を確認してください", "오디오 출력 장치를 확인하세요", "Comprueba la salida de audio");
                default: return zh;
            }
        }
    }
}
