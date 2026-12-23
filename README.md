# 트러스티 벨 한글 패치

Xbox 360 일본판 `트러스티 벨 ~쇼팽의 꿈~`(ISO / XEX / GOD)에 한글 번역을 적용하는 Windows용 패치 프로그램입니다.

## 샘플

<p>
  <img src="samples/sample1.jpg" width="49%">
  <img src="samples/sample2.jpg" width="49%"><br>
  <img src="samples/sample3.jpg" width="49%">
  <img src="samples/sample4.jpg" width="49%">
</p>

## 요구 사항

- Windows 10 이상
- 사용자가 직접 준비한 일본판 정품 게임 (ISO 파일 / XEX 폴더 / GOD 폴더)

## 사용법

1. `TrustyBellKoreanPatcher.exe`를 실행합니다.
2. 원본 게임을 `원본 파일` 영역에 끌어 놓거나, 영역을 눌러 파일을 선택합니다.
   - ISO: `.iso` 파일
   - XEX: `default.xex`가 들어 있는 폴더 또는 `default.xex` 파일
   - GOD: GOD 폴더 또는 GOD 헤더 파일
3. 필요한 치트와 출력 형식(ISO / GOD / XEX, 여러 개 선택 가능)을 고른 뒤 `한글 패치`를 누릅니다.
4. 원본과 같은 폴더에 결과물이 생성됩니다. 같은 이름이 있으면 번호를 붙입니다.
   - ISO: `원본이름_repacked.iso`
   - GOD: `원본이름_GOD` 폴더
   - XEX: `원본이름_XEX` 폴더

원본은 변경하지 않습니다. 필요한 도구는 모두 들어 있어 따로 받을 파일이 없습니다.

## 치트 (선택 사항, 기본값은 모두 꺼짐)

- 어디서나 세이브: 세이브 포인트가 아니어도 필드 메뉴에서 세이브할 수 있습니다.
- 오토 방어: 적의 공격을 자동으로 방어하고, 반격할 수 있으면 반격합니다.
- 전투 종료 시 HP 회복: 전투에 참가한 멤버의 HP를 최대로 회복합니다.
- 적 체력 25% 감소: 보스를 포함한 모든 적의 HP가 75%로 줄어듭니다.
- 2회차 난이도 적용: 1회차에서도 2회차와 같은 난이도로 싸웁니다. 적 체력·공격력·방어력 1.3배, 적이 주는 피해 1.5배를 따로 고를 수도 있습니다. 2회차에서는 게임이 이미 적용하므로 달라지지 않습니다.

## 적용 범위

- 대화, 시스템 메뉴, 아이템 정보
- 오프닝·엔딩 제작진 자막
- 장 제목, 곡 제목, 맵 이름, 곡 목록, 이벤트 자막, 엔딩 손글씨, 메뉴 이미지

타이틀 로고 아래의 작은 부제는 일본어 그대로입니다.

## 다운로드
**[릴리즈 페이지](../../releases)** 에서 다운로드하세요.

본 패치를 다운로드하거나 사용하는 경우 아래의 면책조항 및 이용안내를 확인하고 이에 동의한 것으로 간주합니다.

윈도우/안드로이드/스팀OS 등의 타기종 포팅은 **[해당 사이트](https://view5199.tistory.com/26)** 를 참고하세요.

## 면책조항

본 프로젝트는 비영리 목적의 팬 번역 프로젝트이며, 원작의 저작권은 해당 권리자에게 있습니다.

본 프로젝트는 게임 데이터, 실행 파일 또는 기타 저작권이 있는 원본 데이터를 포함하거나 배포하지 않습니다.

패치를 사용하려면 사용자가 합법적으로 취득한 원본 게임이 필요합니다.

프로젝트 운영자는 본 패치의 사용으로 인해 발생하는 어떠한 손해나 문제에 대해서도 책임을 지지 않습니다.

권리자의 요청이 있을 경우 본 프로젝트는 관련 자료의 공개를 중단하거나 삭제하는 등 필요한 조치를 취할 수 있습니다.

## 라이선스

이 프로젝트는 MIT License를 따릅니다. 자세한 내용은 LICENSE 파일을 참고해 주세요.

Copyright (c) 2026 Gideon

재배포시에는 현재 페이지의 링크를 같이 포함해 주시면 감사하겠습니다.

### Fonts

- 경기천년체: © GYEONGGI PROVINCE. All Rights Reserved.
- 조선궁서체 (장·곡 제목 이미지): Copyright(c) 2020 조선일보사
- Gaegu (엔딩 손글씨 이미지): Copyright 2018 The Gaegu Project Authors, SIL OFL 1.1

### Third-Party Software

This product includes software developed by in <in@fishtank.com>.

자세한 내용은 [docs/THIRD_PARTY_NOTICES.txt](docs/THIRD_PARTY_NOTICES.txt)를 참고해 주세요.

| 이름 | 용도 | 저작권 / 라이선스 |
|---|---|---|
| extract-xiso | ISO 해제·재생성 | Copyright (c) 2003 in, BSD License |
| iso2god-rs | GOD 변환 | Copyright (c) 2023 Ilia Pozdnyakov, MIT License |
| XexTool v6.3 | XEX 처리 | xorloser |
