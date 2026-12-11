# 월-천 UI 스프라이트 팩

도트 스타일(산업용 경고 줄무늬) UI 스프라이트 모음입니다. 모든 스프라이트는 같은 팔레트와 픽셀 그리드로 그렸습니다.

## 폴더 구성
- `x1/` : 원본 크기(게임에는 이걸 쓰세요)
- `x4/` : 4배 확대본(기획서나 발표 자료용)
- `Mockups/` : 화면별 배치 예시(타이틀, 인게임 HUD, 일시정지, 게임오버, 스테이지 클리어, 종료 확인 팝업). 기준 해상도 180x320
- `AllSprites_Sheet.png` : 스프라이트 전체 모음
- `_source/` : 스프라이트를 만든 파이썬 스크립트(`build.py` 실행 시 다시 생성)

| 폴더 | 내용 |
|---|---|
| Panels | 게임오버/스테이지 클리어 패널, 팝업(일시정지·클리어·설정), 종료 확인 대화상자, 결과 줄, 토스트, 9-slice용 조각 |
| Buttons/Blank | 글자 없는 버튼: 노랑·초록·빨강·회청(Steel)·비활성, 크기 3종(52/70/96 x 21), 기본·눌림 |
| Buttons/Labeled | 영문 글자가 들어간 버튼(START, RETRY, RESUME, NEXT, TITLE, HOME, SETTINGS, BACK, QUIT, OK, YES, NO), 기본·눌림 |
| Buttons/Icon | 아이콘 정사각 버튼 24x24(일시정지, 재생, 다시하기, 홈, 설정, 소리, 음악, 닫기, 확인, 좌우 화살표), 공격용 원형 버튼(기본·눌림·비활성) |
| Controls | 체크박스, 스위치(켜짐/꺼짐), 슬라이더(트랙·채움·손잡이) |
| Bars | 게이지 틀(작은 것·큰 것), 채움(노랑·초록·빨강) |
| HUD | 점수/고철/코인 카운터(빈 것·예시), 스테이지 표시판, WARNING 배너, 위험 표시(기차·탱크·배·경고) |
| Icons | 14x14 아이콘 24종 |
| Misc | 경고 줄무늬 타일, 줄무늬 막대, 구분선 |
| Title | 로고 '월-천', 로고 판, 부제목 판(빈 것) |

## Unity 가져오기 설정
1. 텍스처 Import Settings: **Texture Type = Sprite (2D and UI)**, **Filter Mode = Point (no filter)**, **Compression = None**, Generate Mip Maps 끔
2. **Pixels Per Unit**는 모든 스프라이트에 같은 값을 쓰세요.
3. Canvas Scaler: Scale With Screen Size, Reference Resolution **180 x 320**으로 두면 목업과 같은 비율로 맞습니다(1080x1920에서 정확히 6배). Canvas의 **Pixel Perfect**를 켜세요.
4. Image 컴포넌트에서 **Set Native Size** 후 RectTransform Scale은 1로 두세요(크기를 바꿀 땐 정수 배로).

## 9-slice 테두리 (Sprite Editor > Border, 단위 px)
| 스프라이트 | L / R / T / B |
|---|---|
| Panels/Frame_9Slice | 6 / 6 / 6 / 6 |
| Panels/FrameRivets_9Slice | 8 / 8 / 8 / 8 |
| Panels/Inner_9Slice | 4 / 4 / 4 / 4 |
| Buttons/Blank/* (높이 21) | 7 / 7 / 7 / 7 |
| Bars/Bar_Frame_* | 4 / 4 / 4 / 4 |
| Controls/Slider_Track | 3 / 3 / 3 / 3 |
| Panels/Toast_Blank | 6 / 3 / 3 / 3 |
| Panels/ResultRow_Blank | 18 / 4 / 4 / 4 |

9-slice로 쓸 때는 Image Type = **Sliced**, 줄무늬 타일은 Image Type = **Tiled**로 두세요.
패널·팝업 완성본은 정해진 크기로 쓰고, 다른 크기가 필요하면 Frame_9Slice + Inner_9Slice를 겹쳐 만드세요.

## 버튼 상태 바꾸기
Button 컴포넌트에서 Transition = **Sprite Swap**으로 두고
- Pressed Sprite: `_Pressed` 버전
- Disabled Sprite: `Btn_Disabled` (빈 버튼) / `RoundBtn_Attack_Disabled`

## 게이지
`Bar_Fill_*`은 Image Type = **Filled**, Fill Method = Horizontal로 두고 Fill Amount(0~1)로 조절하세요.
채움은 틀 안쪽 (3,3) 위치에 맞춰 넣으면 됩니다.

## 글자
숫자나 한글처럼 바뀌는 글자는 `_Blank` 스프라이트 위에 TextMeshPro로 올리세요. 한글에는 도트 한글 폰트(예: Galmuri 같은 무료 폰트)를 쓰면 스타일이 맞습니다. 폰트는 라이선스를 확인하고 쓰세요.

## 팔레트
| 용도 | 색 |
|---|---|
| 외곽선 | #14110E |
| 판 본체 / 밝은 면 / 어두운 면 | #4A423A / #615749 / #342D27 |
| 안쪽 어두운 판 | #26211D |
| 흰 글자 / 그림자 | #EFEADF / #BDB6A8 |
| 노랑 | #F4B630 (밝게 #FFDA66, 어둡게 #C98A1A) |
| 초록 | #8AD83A (밝게 #C0F27E, 어둡게 #5C9E24) |
| 빨강 | #E0533A (밝게 #FF8F6C, 어둡게 #A8331F) |
| 회청 | #8F9AA6 (밝게 #BCC6CF, 어둡게 #626C77) |

## 전체 목록 (x1 크기)
| 파일 | 크기 |
|---|---|
| Bars/Bar_Fill_Large_Green.png | 118x6 |
| Bars/Bar_Fill_Large_Red.png | 118x6 |
| Bars/Bar_Fill_Large_Yellow.png | 118x6 |
| Bars/Bar_Fill_Small_Green.png | 48x6 |
| Bars/Bar_Fill_Small_Red.png | 48x6 |
| Bars/Bar_Fill_Small_Yellow.png | 48x6 |
| Bars/Bar_Frame_Large.png | 124x12 |
| Bars/Bar_Frame_Small.png | 54x12 |
| Buttons/Blank/Btn_Disabled.png | 70x21 |
| Buttons/Blank/Btn_Green.png | 70x21 |
| Buttons/Blank/Btn_Green_Pressed.png | 70x21 |
| Buttons/Blank/Btn_Red.png | 70x21 |
| Buttons/Blank/Btn_Red_Pressed.png | 70x21 |
| Buttons/Blank/Btn_Small_Disabled.png | 52x21 |
| Buttons/Blank/Btn_Small_Green.png | 52x21 |
| Buttons/Blank/Btn_Small_Green_Pressed.png | 52x21 |
| Buttons/Blank/Btn_Small_Red.png | 52x21 |
| Buttons/Blank/Btn_Small_Red_Pressed.png | 52x21 |
| Buttons/Blank/Btn_Small_Steel.png | 52x21 |
| Buttons/Blank/Btn_Small_Steel_Pressed.png | 52x21 |
| Buttons/Blank/Btn_Small_Yellow.png | 52x21 |
| Buttons/Blank/Btn_Small_Yellow_Pressed.png | 52x21 |
| Buttons/Blank/Btn_Steel.png | 70x21 |
| Buttons/Blank/Btn_Steel_Pressed.png | 70x21 |
| Buttons/Blank/Btn_Wide_Disabled.png | 96x21 |
| Buttons/Blank/Btn_Wide_Green.png | 96x21 |
| Buttons/Blank/Btn_Wide_Green_Pressed.png | 96x21 |
| Buttons/Blank/Btn_Wide_Red.png | 96x21 |
| Buttons/Blank/Btn_Wide_Red_Pressed.png | 96x21 |
| Buttons/Blank/Btn_Wide_Steel.png | 96x21 |
| Buttons/Blank/Btn_Wide_Steel_Pressed.png | 96x21 |
| Buttons/Blank/Btn_Wide_Yellow.png | 96x21 |
| Buttons/Blank/Btn_Wide_Yellow_Pressed.png | 96x21 |
| Buttons/Blank/Btn_Yellow.png | 70x21 |
| Buttons/Blank/Btn_Yellow_Pressed.png | 70x21 |
| Buttons/Icon/IconBtn_ArrowLeft.png | 24x24 |
| Buttons/Icon/IconBtn_ArrowLeft_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_ArrowRight.png | 24x24 |
| Buttons/Icon/IconBtn_ArrowRight_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_Blank.png | 24x24 |
| Buttons/Icon/IconBtn_Blank_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_Check.png | 24x24 |
| Buttons/Icon/IconBtn_Check_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_Close.png | 24x24 |
| Buttons/Icon/IconBtn_Close_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_Home.png | 24x24 |
| Buttons/Icon/IconBtn_Home_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_Music.png | 24x24 |
| Buttons/Icon/IconBtn_MusicOff.png | 24x24 |
| Buttons/Icon/IconBtn_MusicOff_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_Music_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_Pause.png | 24x24 |
| Buttons/Icon/IconBtn_Pause_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_Play.png | 24x24 |
| Buttons/Icon/IconBtn_Play_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_Retry.png | 24x24 |
| Buttons/Icon/IconBtn_Retry_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_Settings.png | 24x24 |
| Buttons/Icon/IconBtn_Settings_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_SoundOff.png | 24x24 |
| Buttons/Icon/IconBtn_SoundOff_Pressed.png | 24x24 |
| Buttons/Icon/IconBtn_SoundOn.png | 24x24 |
| Buttons/Icon/IconBtn_SoundOn_Pressed.png | 24x24 |
| Buttons/Icon/RoundBtn_Attack.png | 36x36 |
| Buttons/Icon/RoundBtn_Attack_Disabled.png | 36x36 |
| Buttons/Icon/RoundBtn_Attack_Pressed.png | 36x36 |
| Buttons/Labeled/Btn_Back.png | 70x21 |
| Buttons/Labeled/Btn_Back_Pressed.png | 70x21 |
| Buttons/Labeled/Btn_Home.png | 70x21 |
| Buttons/Labeled/Btn_Home_Pressed.png | 70x21 |
| Buttons/Labeled/Btn_Next.png | 70x21 |
| Buttons/Labeled/Btn_Next_Pressed.png | 70x21 |
| Buttons/Labeled/Btn_No.png | 70x21 |
| Buttons/Labeled/Btn_No_Pressed.png | 70x21 |
| Buttons/Labeled/Btn_Ok.png | 70x21 |
| Buttons/Labeled/Btn_Ok_Pressed.png | 70x21 |
| Buttons/Labeled/Btn_Quit.png | 70x21 |
| Buttons/Labeled/Btn_Quit_Pressed.png | 70x21 |
| Buttons/Labeled/Btn_Resume.png | 70x21 |
| Buttons/Labeled/Btn_Resume_Pressed.png | 70x21 |
| Buttons/Labeled/Btn_Retry.png | 70x21 |
| Buttons/Labeled/Btn_Retry_Pressed.png | 70x21 |
| Buttons/Labeled/Btn_Small_Back.png | 52x21 |
| Buttons/Labeled/Btn_Small_Back_Pressed.png | 52x21 |
| Buttons/Labeled/Btn_Small_Home.png | 52x21 |
| Buttons/Labeled/Btn_Small_Home_Pressed.png | 52x21 |
| Buttons/Labeled/Btn_Small_Next.png | 52x21 |
| Buttons/Labeled/Btn_Small_Next_Pressed.png | 52x21 |
| Buttons/Labeled/Btn_Small_No.png | 52x21 |
| Buttons/Labeled/Btn_Small_No_Pressed.png | 52x21 |
| Buttons/Labeled/Btn_Small_Ok.png | 52x21 |
| Buttons/Labeled/Btn_Small_Ok_Pressed.png | 52x21 |
| Buttons/Labeled/Btn_Small_Quit.png | 52x21 |
| Buttons/Labeled/Btn_Small_Quit_Pressed.png | 52x21 |
| Buttons/Labeled/Btn_Small_Yes.png | 52x21 |
| Buttons/Labeled/Btn_Small_Yes_Pressed.png | 52x21 |
| Buttons/Labeled/Btn_Start.png | 70x21 |
| Buttons/Labeled/Btn_Start_Pressed.png | 70x21 |
| Buttons/Labeled/Btn_Title.png | 70x21 |
| Buttons/Labeled/Btn_Title_Pressed.png | 70x21 |
| Buttons/Labeled/Btn_Wide_Back.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Back_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Home.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Home_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Next.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Next_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Wide_No.png | 96x21 |
| Buttons/Labeled/Btn_Wide_No_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Ok.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Ok_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Quit.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Quit_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Resume.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Resume_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Retry.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Retry_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Settings.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Settings_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Start.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Start_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Title.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Title_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Yes.png | 96x21 |
| Buttons/Labeled/Btn_Wide_Yes_Pressed.png | 96x21 |
| Buttons/Labeled/Btn_Yes.png | 70x21 |
| Buttons/Labeled/Btn_Yes_Pressed.png | 70x21 |
| Controls/Checkbox_Off.png | 14x14 |
| Controls/Checkbox_On.png | 14x14 |
| Controls/Slider_Fill.png | 76x4 |
| Controls/Slider_Handle.png | 10x14 |
| Controls/Slider_Track.png | 80x8 |
| Controls/Switch_Off.png | 28x14 |
| Controls/Switch_On.png | 28x14 |
| HUD/HUD_Coin_Blank.png | 62x18 |
| HUD/HUD_Coin_Sample.png | 62x18 |
| HUD/HUD_Score_Blank.png | 62x18 |
| HUD/HUD_Score_Sample.png | 62x18 |
| HUD/HUD_Scrap_Blank.png | 62x18 |
| HUD/HUD_Scrap_Sample.png | 62x18 |
| HUD/Indicator_Blank_Red.png | 22x22 |
| HUD/Indicator_Blank_Yellow.png | 22x22 |
| HUD/Indicator_Ship.png | 22x22 |
| HUD/Indicator_Tank.png | 22x22 |
| HUD/Indicator_Train.png | 22x22 |
| HUD/Indicator_Warning.png | 22x22 |
| HUD/StagePlate_1.png | 64x16 |
| HUD/StagePlate_2.png | 64x16 |
| HUD/StagePlate_3.png | 64x16 |
| HUD/StagePlate_Blank.png | 64x16 |
| HUD/WarningBanner_Blank.png | 152x32 |
| HUD/WarningBanner_Warning.png | 152x32 |
| Icons/Icon_ArrowLeft.png | 14x14 |
| Icons/Icon_ArrowRight.png | 14x14 |
| Icons/Icon_Attack.png | 14x14 |
| Icons/Icon_Check.png | 14x14 |
| Icons/Icon_Close.png | 14x14 |
| Icons/Icon_Coin.png | 14x14 |
| Icons/Icon_Flag.png | 14x14 |
| Icons/Icon_Home.png | 14x14 |
| Icons/Icon_Music.png | 14x14 |
| Icons/Icon_MusicOff.png | 14x14 |
| Icons/Icon_Pause.png | 14x14 |
| Icons/Icon_Play.png | 14x14 |
| Icons/Icon_Retry.png | 14x14 |
| Icons/Icon_Scrap.png | 14x14 |
| Icons/Icon_Settings.png | 14x14 |
| Icons/Icon_Ship.png | 14x14 |
| Icons/Icon_Skull.png | 14x14 |
| Icons/Icon_SoundOff.png | 14x14 |
| Icons/Icon_SoundOn.png | 14x14 |
| Icons/Icon_Star.png | 14x14 |
| Icons/Icon_StarEmpty.png | 14x14 |
| Icons/Icon_Tank.png | 14x14 |
| Icons/Icon_Train.png | 14x14 |
| Icons/Icon_Warning.png | 14x14 |
| Misc/Divider_Cap.png | 16x16 |
| Misc/HazardBar.png | 152x8 |
| Misc/HazardStripe_Tile.png | 12x12 |
| Panels/Dialog_Blank.png | 128x84 |
| Panels/Dialog_Quit.png | 128x84 |
| Panels/FrameRivets_9Slice.png | 24x24 |
| Panels/Frame_9Slice.png | 24x24 |
| Panels/Inner_9Slice.png | 12x12 |
| Panels/Panel_GameOver.png | 152x94 |
| Panels/Panel_Large_Blank.png | 152x94 |
| Panels/Panel_StageClear.png | 152x94 |
| Panels/Popup_Blank.png | 152x184 |
| Panels/Popup_Clear.png | 152x184 |
| Panels/Popup_Paused.png | 152x184 |
| Panels/Popup_Settings.png | 152x184 |
| Panels/ResultRow_Blank.png | 128x18 |
| Panels/ResultRow_Coin.png | 128x18 |
| Panels/ResultRow_Scrap.png | 128x18 |
| Panels/ScrapResult_Blank.png | 130x26 |
| Panels/ScrapResult_Sample.png | 130x26 |
| Panels/Toast_Blank.png | 120x20 |
| Title/Logo.png | 88x46 |
| Title/Logo_Plate.png | 152x82 |
| Title/SubtitlePlate_Blank.png | 124x18 |
