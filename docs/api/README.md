# API Reference

Auto-generated from XML doc comments. One file per public type, grouped by module.

Regenerate with:

```bash
python tools/gen_api_docs.py
```

## Chuvadi.Barcodes

| Type | Kind | Description |
|---|---|---|
| [BarcodeFormat](Core/BarcodeFormat.md) | enum | The symbologies supported by Chuvadi Barcodes. |
| [BarcodeFormats](Core/BarcodeFormats.md) | enum | A set of symbologies, used to choose which formats a reader looks for. |
| [BarcodeLimitExceededException](Core/BarcodeLimitExceededException.md) | class | Thrown when an input passes one of the configured safety limits. |
| [BitMatrix](Core/BitMatrix.md) | class | An immutable rectangular grid of modules. `true` means dark. |
| [DataMatrixFnc1Mode](Core/DataMatrixFnc1Mode.md) | enum | FNC1 use in a Data Matrix symbol. |
| [DataMatrixSize](Core/DataMatrixSize.md) | class | A Data Matrix ECC 200 symbol size. |
| [ImageDecodeWarning](Core/ImageDecodeWarning.md) | record | Something an image decoder did not decode, reported instead of being dropped silently (Rule 5 T5-16). |
| [ImageDecodeWarningKind](Core/ImageDecodeWarningKind.md) | enum | What an `ImageDecodeWarning` reports. |
| [ImageTrailerContent](Core/ImageTrailerContent.md) | enum | What ignored trailing data was recognised as. |
| [LuminanceImage](Core/LuminanceImage.md) | class | An immutable 8-bit greyscale image (0 = black, 255 = white), the input the reader works on. |
| [MatrixSymbol](Core/MatrixSymbol.md) | class | An encoded two-dimensional symbol: its module grid and its required quiet zone. |
| [MicroQrErrorCorrectionLevel](Core/MicroQrErrorCorrectionLevel.md) | enum | The error-correction levels of Micro QR Code. |
| [PixelBuffer](Core/PixelBuffer.md) | class | An image as 8-bit pixels with a row stride. |
| [PixelFormat](Core/PixelFormat.md) | enum | Layout of one pixel in a `PixelBuffer`. |
| [QrErrorCorrectionLevel](Core/QrErrorCorrectionLevel.md) | enum | The four error-correction levels of QR Code Model 2. |
| [QrFnc1Mode](Core/QrFnc1Mode.md) | enum | FNC1 use in a QR Code symbol. |
| [QrStructuredAppendInfo](Core/QrStructuredAppendInfo.md) | record | The structured-append header of one symbol in a set. |
| [ReadLimits](Core/ReadLimits.md) | record | Safety limits for reading images and symbols. `Default` applies unless a caller passes another instance; `ForTrustedInput` lifts them for input the caller trusts. |
| [SymbologyIdentifier](Core/SymbologyIdentifier.md) | record struct | The symbology identifier a reader reports with its data: a symbology letter and a modifier, written "]" + letter + modifier ("]Q1", "]C1"). |

## Chuvadi.Barcodes.Decoders

| Type | Kind | Description |
|---|---|---|
| [AssembledMessage](Decoders/AssembledMessage.md) | class | One structured-append message put together from its parts (Rule 5 B-53). |
| [BarcodeReader](Decoders/BarcodeReader.md) | class | Reads QR Code and Micro QR symbols from images. |
| [BarcodeResult](Decoders/BarcodeResult.md) | class | One symbol read from an image. |
| [DecodedSegment](Decoders/DecodedSegment.md) | class | One data segment exactly as stored in the symbol. |
| [DecodedSegmentMode](Decoders/DecodedSegmentMode.md) | enum | The data mode of a decoded segment. |
| [DefaultTextEncoding](Decoders/DefaultTextEncoding.md) | enum | How byte-mode data with no ECI in force becomes text (Rule 5 B-56, D-431 Q-6). |
| [ImagePoint](Decoders/ImagePoint.md) | record struct | A point in input-pixel coordinates (x right, y down; pixel centres at +0.5). |
| [QrDetails](Decoders/QrDetails.md) | class | What a QR Code or Micro QR Code symbol held beyond its data: version, mask, error-correction level, how much correction was needed, and its data segments (Rule 5 A-208 (b′), Q-202). |
| [QrStructuredAppendAssembler](Decoders/QrStructuredAppendAssembler.md) | class | Puts structured-append parts back together (Rule 5 B-53). |
| [ReadEffort](Decoders/ReadEffort.md) | enum | How much work the reader puts into one image (Rule 5 B-82). |
| [ReadOptions](Decoders/ReadOptions.md) | record | Options for `BarcodeReader`. |
| [TextDecodingFailure](Decoders/TextDecodingFailure.md) | record | Why a result has no text. `BarcodeResult.Bytes` is always present. |
| [TextDecodingFailureReason](Decoders/TextDecodingFailureReason.md) | enum | Why `BarcodeResult.Text` is null. |
| [TextSource](Decoders/TextSource.md) | enum | Where the interpretation behind `BarcodeResult.Text` came from. |

## Chuvadi.Barcodes.Encoders

| Type | Kind | Description |
|---|---|---|
| [BarcodeEncodingException](Encoders/BarcodeEncodingException.md) | class | Thrown when data cannot be encoded as asked. |
| [BarcodeEncodingFailure](Encoders/BarcodeEncodingFailure.md) | enum | Why an encode call failed. |
| [DataMatrixCharacterSet](Encoders/DataMatrixCharacterSet.md) | enum | How the text overload of the Data Matrix encoder turns characters into bytes. |
| [DataMatrixEncodeOptions](Encoders/DataMatrixEncodeOptions.md) | record | Options for `DataMatrixEncoder`. |
| [DataMatrixEncoder](Encoders/DataMatrixEncoder.md) | class | Encodes data as Data Matrix ECC 200 symbols. |
| [DataMatrixLeftoverHandling](Encoders/DataMatrixLeftoverHandling.md) | enum | What `DataMatrixEncoder` does with leftovers: characters at the end of an explicit segment that its encodation can't finish there. |
| [DataMatrixMacro](Encoders/DataMatrixMacro.md) | enum | The message header and trailer a Data Matrix symbol can carry as one codeword. |
| [DataMatrixSegment](Encoders/DataMatrixSegment.md) | class | One explicit data segment of a Data Matrix symbol. |
| [DataMatrixSegmentMode](Encoders/DataMatrixSegmentMode.md) | enum | The kind of a `DataMatrixSegment`. |
| [DataMatrixShape](Encoders/DataMatrixShape.md) | enum | Which Data Matrix sizes the encoder may choose from. |
| [DataMatrixSymbol](Encoders/DataMatrixSymbol.md) | class | An encoded Data Matrix symbol. |
| [MicroQrEncodeOptions](Encoders/MicroQrEncodeOptions.md) | record | Options for `MicroQrEncoder`. |
| [MicroQrEncoder](Encoders/MicroQrEncoder.md) | class | Encodes data as Micro QR Code symbols (M1–M4). |
| [MicroQrSymbol](Encoders/MicroQrSymbol.md) | class | An encoded Micro QR Code symbol. |
| [QrCharacterSet](Encoders/QrCharacterSet.md) | enum | How the text overloads of the QR encoders turn characters into bytes. |
| [QrEncodeOptions](Encoders/QrEncodeOptions.md) | record | Options for `QrEncoder`. |
| [QrEncoder](Encoders/QrEncoder.md) | class | Encodes data as QR Code Model 2 symbols. |
| [QrSegment](Encoders/QrSegment.md) | class | One explicit data segment of a QR or Micro QR symbol. |
| [QrSegmentMode](Encoders/QrSegmentMode.md) | enum | The kind of a QR data segment. |
| [QrStructuredAppendOptions](Encoders/QrStructuredAppendOptions.md) | record | Options for `QrEncoder.EncodeStructuredAppend(string, QrStructuredAppendOptions?, System.Threading.CancellationToken)`. |
| [QrSymbol](Encoders/QrSymbol.md) | class | An encoded QR Code Model 2 symbol. |

## Chuvadi.Barcodes.Imaging

| Type | Kind | Description |
|---|---|---|
| [ExifStatus](Imaging/ExifStatus.md) | enum | What the reader found in an image's EXIF block. |
| [ImageDecodingException](Imaging/ImageDecodingException.md) | class | Thrown when an image file is malformed or uses an unsupported feature. |
| [ImageDecodingFailure](Imaging/ImageDecodingFailure.md) | enum | Why an image file could not be read. |
| [ImageFileFormat](Imaging/ImageFileFormat.md) | enum | Image file formats the readers understand. |
| [ImageInfo](Imaging/ImageInfo.md) | record | Header facts about an image file. |
| [ImageReader](Imaging/ImageReader.md) | class | Reads PNG or JPEG files, chosen by their signature. |
| [JpegReader](Imaging/JpegReader.md) | class | Reads JPEG files: baseline, extended sequential and progressive, 8-bit, Huffman-coded. |
| [PngReader](Imaging/PngReader.md) | class | Reads PNG files. |

## Chuvadi.Barcodes.Rendering

| Type | Kind | Description |
|---|---|---|
| [PngRenderOptions](Rendering/PngRenderOptions.md) | record | Options for `PngRenderer`. |
| [PngRenderer](Rendering/PngRenderer.md) | class | Renders symbols as 1-bit indexed PNG images with an exact integer module size. |
| [RasterRenderOptions](Rendering/RasterRenderOptions.md) | record | Options for `RasterRenderer`. |
| [RasterRenderer](Rendering/RasterRenderer.md) | class | Renders symbols as 8-bit greyscale images (dark 0, light 255). |
| [RenderLimits](Rendering/RenderLimits.md) | record | Safety limits for rendering. `Default` is used unless a caller passes another instance; `ForTrustedInput` lifts them. |
| [SvgRenderOptions](Rendering/SvgRenderOptions.md) | record | Options for `SvgRenderer`. |
| [SvgRenderer](Rendering/SvgRenderer.md) | class | Renders symbols as SVG: one path for all dark modules, horizontal runs merged. |
