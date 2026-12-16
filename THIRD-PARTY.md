# 第三方组件

## Adobe Flash Player 独立播放器

`kernels\flash-11.4-sa.exe` 与 `kernels\flash-32.0-sa.exe` 是 Adobe Flash Player 的独立播放器（projector），分别对应 11.4 r402 与 32.0 r0。文件仅重命名，字节未修改；构建时它们作为资源嵌入 `swf2exe_rebuild.exe`，运行时释放到 `%LOCALAPPDATA%\SwfToExe\kernels` 并校验 SHA-256。发行压缩包不单独包含 `kernels\` 目录。

| 文件 | 版本 | 字节数 | SHA-256 |
| --- | --- | --- | --- |
| `kernels\flash-11.4-sa.exe` | 11.4.402.278 | 8,872,368 | `B277D396B95267ACFDEC357BACD53B696D73D1155745B022464F631C14DE5FCC` |
| `kernels\flash-32.0-sa.exe` | 32.0.0.363 | 15,469,112 | `5ACBC0793EE17356A5851C7E285B941544FAC53CF6ECD1404412D0648B1D49D8` |

可用 `Get-FileHash` 核对。

Flash Player 的版权归 Adobe 所有。本项目只把播放器与用户提供的 SWF 拼接成一个可执行文件，不修改播放器，也不包含 Adobe 的源代码。分发或再分发这些播放器文件前，请自行确认适用的许可条款。

## 原程序

`sWf2eXe.exe`（Trong SWF to EXE Converter，© Trong® Corporation）仅作为格式与行为的参考，本项目不包含其代码。
