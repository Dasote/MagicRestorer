# AIエンジン評価メモ

更新日: 2026-07-17

## 現行構成

- Real-ESRGAN ncnn Vulkan v0.2.0 (20220424)
- RIFE ncnn Vulkan 20221029
- VulkanによるローカルGPU処理。クラウド、従量課金API、有料SDKなし。
- 公式リリース確認時点で、両ncnn実行ファイルに新しい公開版はない。

## 次に比較する候補

### 1. waifu2x-ncnn-vulkan（アニメ向け軽量候補）

- 公式: https://github.com/nihui/waifu2x-ncnn-vulkan
- MIT、Windows向けポータブル実行ファイルあり。2026-07-17確認時の最新公開版は20250915。
- 現行と同じフォルダ入力、GPU、タイル、load/proc/save設定を持つため、Magic Restorerへ隔離実装しやすい。
- アニメ・線画向け候補であり、実写の既定モデルにはしない。同一素材で速度、SSIM、輪郭、色面、ちらつきを比較してから追加する。

### 2. Real-CUGAN ncnn Vulkan（アニメ向け品質候補）

- 公式: https://github.com/nihui/realcugan-ncnn-vulkan
- MIT、Windows向けポータブル実行ファイルあり。公式自身がearly developmentと明記。
- 2/3/4倍とノイズ強度を選べるが、安定性とフレーム間ちらつきの検証が必要。既定採用はしない。

### 3. 公式Real-ESRGAN PyTorch動画推論（CUDA比較候補）

- 公式: https://github.com/xinntao/Real-ESRGAN
- BSD-3-Clause。公式`inference_realesrgan_video.py`はCUDA、複数プロセス、動画分割を扱える。
- tiny general x4v3等、現行ncnnパッケージにないモデルを比較できる。
- Python、PyTorch、CUDA関連依存が大きく、現在の軽いポータブル構成を損ねやすい。別エンジンとして隔離し、起動時間・VRAM・総容量・速度・画質を測定する。

### 4. vs-mlrt / TensorRT（NVIDIA高速化の研究候補）

- 公式: https://github.com/AmusementClub/vs-mlrt
- GPL-3.0。RealESRGAN、Real-CUGAN、RIFE等をVapourSynthから利用可能。
- 公式説明ではTensorRTは機種別エンジン構築が必要だが、CUDAバックエンドより通常かなり高速。ncnnより依存容量と導入複雑度が大きい。
- 公開準備は保留中のため、当面は個人環境内の隔離ベンチマーク候補。現行ncnnを削除・置換しない。

## 採用条件

1. 無料でローカル実行でき、実行時課金がない。
2. 公式配布元、ハッシュ、ライセンス、保存先を記録できる。
3. 現行の30秒基準動画と、実写・アニメ・低解像度・1440p素材で比較する。
4. 総時間、AI fps、GPU/VRAM、初回準備時間、ディスク容量、SSIM、フレーム間ちらつき、目視結果を記録する。
5. 画質を下げる高速モードは明示的な選択肢にし、既定にしない。
6. 失敗時に現行ncnnエンジンへ安全に戻せる構成にする。

## 結論

最初の比較対象は導入が軽い`waifu2x-ncnn-vulkan`、最大高速化の研究対象は`vs-mlrt / TensorRT`とする。今回はα v0.4の安定性を優先し、未比較エンジンのダウンロード・既定化は行わない。
