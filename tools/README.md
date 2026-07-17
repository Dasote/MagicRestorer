# 外部ツールの配置

第三者バイナリとAIモデルは、このソースZIPには含まれていません。

## FFmpeg

次のどちらかへ配置します。

```text
tools/ffmpeg/bin/ffmpeg.exe
tools/ffmpeg/bin/ffprobe.exe
```

または、FFmpegをPATHへ登録します。

## Real-ESRGAN ncnn Vulkan

公式リリースを展開し、次の構造にします。

```text
tools/realesrgan/
  realesrgan-ncnn-vulkan.exe
  models/
    realesr-animevideov3-x2.bin
    realesr-animevideov3-x2.param
    realesr-animevideov3-x4.bin
    realesr-animevideov3-x4.param
    realesrgan-x4plus.bin
    realesrgan-x4plus.param
    ...
```

## RIFE ncnn Vulkan

公式リリースを展開し、次の構造にします。

```text
tools/rife/
  rife-ncnn-vulkan.exe
  models/
    rife-v4.6/
      ...
```

配布物によってはモデルが `tools/rife/rife-v4.6/` に置かれています。Magic Restorerは両方を探索します。

## 環境変数による上書き

任意の場所に置く場合は、次の環境変数を使用できます。

```text
MAGIC_RESTORER_FFMPEG
MAGIC_RESTORER_FFPROBE
MAGIC_RESTORER_REALESRGAN
MAGIC_RESTORER_RIFE
```

値には各exeの絶対パスを指定します。
