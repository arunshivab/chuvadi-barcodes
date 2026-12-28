# Budget fixture

`sheet-C-crumple-blur.png` (2,480 × 3,508, 8-bit grey, 8.7 MP) is the Checker's synthetic degradation of our own photo sheet C (`corpus/photo-sheets/sheet-C.png`). It was made by the Checker's generator (D-1069, recipe `crumple-blur`): a smooth random displacement warp of amplitude 10 px and wavelength 250 px, shading from the displacement gradient, then a Gaussian blur of sigma 2.0, all with a fixed seed. The pixels are exactly the Checker's; the file was recompressed losslessly to save space.

It is the failing case for D-045. Read at `Thorough` with the default limits, t2c ran out of attempt budget on retries before C18 got its first attempt; t2b reads it.
