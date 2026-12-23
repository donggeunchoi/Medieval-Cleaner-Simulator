[도구 상점]에서 웹용 GLB의 텍스처를 옮길 때 상품이 모두 흰색으로 보이던 증상을 해결했다.

## 증상과 재현 조건

`web/economy/models`의 GLB를 Blender로 열어 텍스처를 `.png`로 저장하고 Unity에 가져오면 상품이 흰색으로 표시됐다. 재질의 `_BaseMap`은 비어 있었고 콘솔에는 텍스처 오류가 눈에 띄지 않았다. Blender 미리보기는 정상이었다.

## 원인과 수정

웹용 GLB의 텍스처는 WebP다. Blender에서 `file_format`을 PNG로 지정해 저장했지만 압축된 원본이 그대로 기록되어 확장자만 `.png`인 WebP 파일이 됐다. 파일 앞부분이 `RIFF....WEBP`인 것으로 확인했다. Unity는 이 파일을 텍스처로 읽지 못했다.

Pillow로 8개 파일을 열어 실제 PNG로 다시 저장했다. 대상은 `Art/House/ToolShop/T_*_BaseColor.png`다.

## 검증 결과

다시 가져온 뒤 상품 8종의 재질에 텍스처가 연결됐고 `ToolShopInterior_Test` 화면에서 원래 색으로 표시됐다. 같은 GLB를 쓸 때는 텍스처 파일의 앞부분이 `89 50 4E 47`인지 먼저 확인한다.

[오류 해결 기록 목차](README.md) · [도구 상점](../features/tool-shop.md)
