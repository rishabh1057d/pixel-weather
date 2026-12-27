# Builds the test programs into bin\.
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force bin,tests\out | Out-Null
$font='-resource:assets\HedvigLettersSans-Regular.ttf,font.ttf'; $draw='src\Scene.cs','src\Overlay.cs','src\Presenter.cs','src\Lettering.cs','src\Surface.cs','src\Native.cs'
& $csc -nologo -optimize+ -out:bin\Golden.exe src\Scene.cs src\Overlay.cs tests\Golden.cs
& $csc -nologo -optimize+ -unsafe -nowarn:649 -out:bin\Even.exe @draw tests\Even.cs
& $csc -nologo -optimize+ -unsafe -nowarn:649 $font -out:bin\Shots.exe @draw tests\Shots.cs
& $csc -nologo -optimize+ -unsafe -nowarn:649 $font -out:bin\Walls.exe @draw tests\Walls.cs
& $csc -nologo -optimize+ -out:bin\Net.exe src\Scene.cs src\Weather.cs src\Http.cs src\Facts.cs tests\Net.cs
& $csc -nologo -optimize+ -out:bin\MakeIcon.exe src\Scene.cs tests\MakeIcon.cs
& $csc -nologo -optimize+ -nowarn:649 -out:bin\FactsTest.exe src\Scene.cs src\Weather.cs src\Http.cs src\Facts.cs src\Update.cs tests\FactsTest.cs
& $csc -nologo -optimize+ -unsafe $font -out:bin\Letters.exe src\Lettering.cs tests\Letters.cs
& $csc -nologo -optimize+ -unsafe -nowarn:649 $font -out:bin\Cards.exe @draw tests\Cards.cs
& $csc -nologo -optimize+ -nowarn:649 -out:bin\Terminal.exe src\Scene.cs src\Overlay.cs src\Weather.cs src\Http.cs src\Facts.cs terminal\Card.cs tests\Terminal.cs
& $csc -nologo -out:bin\Rest.exe -r:System.Windows.Forms.dll,System.Drawing.dll tests\Rest.cs
& $csc -nologo -out:bin\Under.exe -r:System.Windows.Forms.dll tests\Under.cs
