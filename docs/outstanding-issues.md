# Outstanding issues

| Issue | When to act |
| ----- | ----------- |
| `BarrierGridIllusionGenerator` ignores the EXIF rotation of photos, so one taken with the camera turned is drawn sideways. `ImageHelper.RenderBitmap` could apply `SKCodec.EncodedOrigin`. | An input photo comes out sideways. |
