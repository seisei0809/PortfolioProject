param(
    [ValidateSet("Debug", "Release", "All")]
    [string]$Configuration = "All",

    [ValidateSet("Assimp", "OpenAL", "PhysX", "SDL3", "Effekseer")]
    [string[]]$Libraries = @("Assimp", "OpenAL", "PhysX", "SDL3", "Effekseer"),

    [string]$EffekseerArchive = "",

    [switch]$Clean
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$AssimpRepository = "https://github.com/assimp/assimp.git"
$AssimpTag = "v6.0.5"
$AssimpCommit = "392a658f9c271be965271f45e7521a1b80ea4392"

$OpenAlRepository = "https://github.com/kcat/openal-soft.git"
$OpenAlTag = "1.24.3"
$OpenAlCommit = "dc7d7054a5b4f3bec1dc23a42fd616a0847af948"

$PhysXRepository = "https://github.com/NVIDIA-Omniverse/PhysX.git"
$PhysXTag = "110.1-omni-and-physx-5.9.0"
$PhysXCommit = "517a0073715120e114ee055b63b26c95e00d9039"

$SdlRepository = "https://github.com/libsdl-org/SDL.git"
$SdlTag = "release-3.4.16"
$SdlCommit = "fa2c02bb6e21974a89ea9824bc53c9932abe5f9c"

$EffekseerVersion = "1.80.7"
$EffekseerUrl = "https://github.com/effekseer/Effekseer/releases/download/1.80.7/EffekseerForCpp1.80.7.zip"
$EffekseerSha256 = "92ba44ba838706f9f0cf0b0bc507e0a8a0427ef57793cecf29c5ca621a34c3b5"

$ThirdPartyDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$CoreDirectory = Split-Path -Parent $ThirdPartyDirectory
$ProjectDirectory = Split-Path -Parent $CoreDirectory
$ArtifactsDirectory = Join-Path $ProjectDirectory "artifacts"
$SourceRoot = Join-Path $ArtifactsDirectory "thirdparty-static-src"
$BuildRoot = Join-Path $ArtifactsDirectory "thirdparty-static-build"

function Assert-PathUnderRoot {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Path,

        [Parameter(Mandatory = $true)]
        [string]$Root
    )

    $fullPath = [System.IO.Path]::GetFullPath($Path)
    $fullRoot = [System.IO.Path]::GetFullPath($Root)
    if (!$fullRoot.EndsWith([System.IO.Path]::DirectorySeparatorChar)) {
        $fullRoot += [System.IO.Path]::DirectorySeparatorChar
    }

    if (!$fullPath.StartsWith($fullRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Path is outside the expected root: $fullPath"
    }
}

function Invoke-CheckedCommand {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Command,

        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    Write-Host "> $Command $($Arguments -join ' ')"
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Command failed with exit code ${LASTEXITCODE}: $Command"
    }
}

function Import-VisualStudioEnvironment {
    $vsWhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
    if (!(Test-Path -LiteralPath $vsWhere)) {
        throw "vswhere.exe was not found: $vsWhere"
    }

    $installationPath = & $vsWhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($installationPath)) {
        throw "Visual Studio with the C++ x64 toolchain was not found."
    }

    $vsDevCmd = Join-Path $installationPath.Trim() "Common7\Tools\VsDevCmd.bat"
    if (!(Test-Path -LiteralPath $vsDevCmd)) {
        throw "VsDevCmd.bat was not found: $vsDevCmd"
    }

    $commandLine = "`"$vsDevCmd`" -arch=x64 -host_arch=x64 >nul && set"
    $environmentLines = & $env:ComSpec /d /s /c $commandLine
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to initialize the Visual Studio developer environment."
    }

    foreach ($line in $environmentLines) {
        if ($line -match '^([^=]+)=(.*)$') {
            Set-Item -Path "Env:$($matches[1])" -Value $matches[2]
        }
    }

    if (!(Get-Command cl.exe -ErrorAction SilentlyContinue)) {
        throw "cl.exe was not found after initializing Visual Studio."
    }
    if (!(Get-Command nmake.exe -ErrorAction SilentlyContinue)) {
        throw "nmake.exe was not found after initializing Visual Studio."
    }
    if (!(Get-Command cmake.exe -ErrorAction SilentlyContinue)) {
        throw "cmake.exe was not found. Install CMake or add it to PATH."
    }
}

function Ensure-PinnedRepository {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Name,

        [Parameter(Mandatory = $true)]
        [string]$Repository,

        [Parameter(Mandatory = $true)]
        [string]$Tag,

        [Parameter(Mandatory = $true)]
        [string]$Commit,

        [Parameter(Mandatory = $true)]
        [string]$Destination
    )

    Assert-PathUnderRoot -Path $Destination -Root $SourceRoot

    if (!(Test-Path -LiteralPath (Join-Path $Destination ".git"))) {
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $Destination) | Out-Null
        Invoke-CheckedCommand -Command "git" -Arguments @(
            "clone",
            "--branch", $Tag,
            "--depth", "1",
            $Repository,
            $Destination
        )
    }

    $actualRepository = (& git -C $Destination remote get-url origin).Trim()
    if ($LASTEXITCODE -ne 0 -or $actualRepository -ne $Repository) {
        throw "$Name source has an unexpected origin: $actualRepository"
    }

    $actualCommit = (& git -C $Destination rev-parse HEAD).Trim()
    if ($LASTEXITCODE -ne 0 -or $actualCommit -ne $Commit) {
        throw "$Name source is not the pinned commit. Expected $Commit, actual $actualCommit."
    }

    Write-Host "$Name source verified: $Tag ($Commit)"
}

function Prepare-BuildDirectory {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Directory
    )

    Assert-PathUnderRoot -Path $Directory -Root $BuildRoot

    if ($Clean -and (Test-Path -LiteralPath $Directory)) {
        $resolvedBuildRoot = [System.IO.Path]::GetFullPath($BuildRoot)
        $resolvedDirectory = [System.IO.Path]::GetFullPath($Directory)
        Write-Host "Removing generated build directory: $resolvedDirectory"
        Remove-Item -LiteralPath $resolvedDirectory -Recurse -Force
    }

    New-Item -ItemType Directory -Force -Path $Directory | Out-Null
}

function Get-OnlyFile {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Root,

        [Parameter(Mandatory = $true)]
        [string]$Filter
    )

    $files = @(Get-ChildItem -LiteralPath $Root -Recurse -File -Filter $Filter)
    if ($files.Count -ne 1) {
        throw "Expected exactly one '$Filter' below '$Root', found $($files.Count)."
    }
    return $files[0].FullName
}

function Copy-Library {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Source,

        [Parameter(Mandatory = $true)]
        [string]$DestinationDirectory
    )

    New-Item -ItemType Directory -Force -Path $DestinationDirectory | Out-Null
    Copy-Item -LiteralPath $Source -Destination (Join-Path $DestinationDirectory (Split-Path -Leaf $Source)) -Force
    Write-Host "Copied: $(Split-Path -Leaf $Source) -> $DestinationDirectory"
}

function Build-Assimp {
    param(
        [Parameter(Mandatory = $true)]
        [string]$SourceDirectory,

        [Parameter(Mandatory = $true)]
        [string]$BuildConfiguration
    )

    $configurationLower = $BuildConfiguration.ToLowerInvariant()
    $buildDirectory = Join-Path $BuildRoot "assimp-$configurationLower-fbx-static"
    Prepare-BuildDirectory -Directory $buildDirectory

    Invoke-CheckedCommand -Command "cmake" -Arguments @(
        "-S", $SourceDirectory,
        "-B", $buildDirectory,
        "-G", "NMake Makefiles",
        "-DCMAKE_BUILD_TYPE=$BuildConfiguration",
        "-DBUILD_SHARED_LIBS=OFF",
        "-DASSIMP_BUILD_TESTS=OFF",
        "-DASSIMP_BUILD_ASSIMP_TOOLS=OFF",
        "-DASSIMP_BUILD_SAMPLES=OFF",
        "-DASSIMP_BUILD_ALL_IMPORTERS_BY_DEFAULT=OFF",
        "-DASSIMP_BUILD_FBX_IMPORTER=ON",
        "-DASSIMP_BUILD_ALL_EXPORTERS_BY_DEFAULT=OFF",
        "-DASSIMP_BUILD_ZLIB=ON",
        "-DUSE_STATIC_CRT=ON",
        "-DCMAKE_POLICY_DEFAULT_CMP0091=NEW",
        '-DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded$<$<CONFIG:Debug>:Debug>'
    )
    Invoke-CheckedCommand -Command "cmake" -Arguments @("--build", $buildDirectory, "--target", "assimp")

    $destination = Join-Path $ThirdPartyDirectory "Assimp\lib-static\$BuildConfiguration"
    if ($BuildConfiguration -eq "Debug") {
        Copy-Library -Source (Join-Path $buildDirectory "lib\assimp-vc143-mtd.lib") -DestinationDirectory $destination
        Copy-Library -Source (Join-Path $buildDirectory "contrib\zlib\zlibstaticd.lib") -DestinationDirectory $destination
    }
    else {
        Copy-Library -Source (Join-Path $buildDirectory "lib\assimp-vc143-mt.lib") -DestinationDirectory $destination
        Copy-Library -Source (Join-Path $buildDirectory "contrib\zlib\zlibstatic.lib") -DestinationDirectory $destination
    }

    Copy-Item -LiteralPath (Join-Path $SourceDirectory "LICENSE") -Destination (Join-Path $ThirdPartyDirectory "Assimp\LICENSE") -Force
    Copy-Item -LiteralPath (Join-Path $SourceDirectory "contrib\zlib\LICENSE") -Destination (Join-Path $ThirdPartyDirectory "Assimp\ZLIB-LICENSE") -Force
}

function Build-OpenAl {
    param(
        [Parameter(Mandatory = $true)]
        [string]$SourceDirectory,

        [Parameter(Mandatory = $true)]
        [string]$BuildConfiguration
    )

    $configurationLower = $BuildConfiguration.ToLowerInvariant()
    $buildDirectory = Join-Path $BuildRoot "openal-$configurationLower-static"
    Prepare-BuildDirectory -Directory $buildDirectory

    Invoke-CheckedCommand -Command "cmake" -Arguments @(
        "-S", $SourceDirectory,
        "-B", $buildDirectory,
        "-G", "NMake Makefiles",
        "-DCMAKE_BUILD_TYPE=$BuildConfiguration",
        "-DLIBTYPE=STATIC",
        "-DFORCE_STATIC_VCRT=ON",
        "-DCMAKE_POLICY_DEFAULT_CMP0091=NEW",
        '-DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded$<$<CONFIG:Debug>:Debug>',
        "-DALSOFT_UTILS=OFF",
        "-DALSOFT_EXAMPLES=OFF",
        "-DALSOFT_TESTS=OFF",
        "-DALSOFT_INSTALL=OFF",
        "-DALSOFT_BACKEND_WASAPI=ON",
        "-DALSOFT_BACKEND_WINMM=OFF",
        "-DALSOFT_BACKEND_DSOUND=OFF",
        "-DALSOFT_BACKEND_JACK=OFF",
        "-DALSOFT_BACKEND_OBOE=OFF",
        "-DALSOFT_BACKEND_OPENSL=OFF",
        "-DALSOFT_BACKEND_OTHERIO=OFF",
        "-DALSOFT_BACKEND_PIPEWIRE=OFF",
        "-DALSOFT_BACKEND_PORTAUDIO=OFF",
        "-DALSOFT_BACKEND_PULSEAUDIO=OFF",
        "-DALSOFT_BACKEND_SDL2=OFF",
        "-DALSOFT_BACKEND_SDL3=OFF",
        "-DALSOFT_BACKEND_WAVE=OFF",
        "-DALSOFT_BACKEND_COREAUDIO=OFF"
    )
    Invoke-CheckedCommand -Command "cmake" -Arguments @("--build", $buildDirectory, "--target", "OpenAL")

    $destination = Join-Path $ThirdPartyDirectory "OpenALSoft\lib-static\$BuildConfiguration"
    Copy-Library -Source (Join-Path $buildDirectory "OpenAL32.lib") -DestinationDirectory $destination

    $sourceHeaders = Join-Path $SourceDirectory "include\AL\*"
    $destinationHeaders = Join-Path $ThirdPartyDirectory "OpenALSoft\include\AL"
    New-Item -ItemType Directory -Force -Path $destinationHeaders | Out-Null
    Copy-Item -Path $sourceHeaders -Destination $destinationHeaders -Force
    Write-Host "OpenAL Soft 1.24.3 public headers synchronized."
}

function Build-PhysX {
    param(
        [Parameter(Mandatory = $true)]
        [string]$RepositoryDirectory,

        [Parameter(Mandatory = $true)]
        [string]$BuildConfiguration
    )

    $configurationLower = $BuildConfiguration.ToLowerInvariant()
    $sourceDirectory = Join-Path $RepositoryDirectory "physx"
    $buildDirectory = Join-Path $BuildRoot "physx-$configurationLower-static-nmake"
    $outputLibraryDirectory = Join-Path $buildDirectory "out-lib"
    $outputBinaryDirectory = Join-Path $buildDirectory "out-bin"
    Prepare-BuildDirectory -Directory $buildDirectory

    Invoke-CheckedCommand -Command "cmake" -Arguments @(
        "-S", $sourceDirectory,
        "-B", $buildDirectory,
        "-G", "NMake Makefiles",
        "-DCMAKE_BUILD_TYPE=$configurationLower",
        '-DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded$<$<CONFIG:debug>:Debug>',
        "-DPX_GENERATE_STATIC_LIBRARIES=ON",
        "-DNV_USE_STATIC_WINCRT=ON",
        "-DPX_BUILDSNIPPETS=OFF",
        "-DPX_BUILDPVDRUNTIME=OFF",
        "-DPX_GENERATE_GPU_PROJECTS=OFF",
        "-DPX_OUTPUT_LIB_DIR:PATH=$outputLibraryDirectory",
        "-DPX_OUTPUT_BIN_DIR:PATH=$outputBinaryDirectory"
    )
    Invoke-CheckedCommand -Command "cmake" -Arguments @(
        "--build", $buildDirectory,
        "--target",
        "PhysX",
        "PhysXCommon",
        "PhysXFoundation",
        "PhysXExtensions",
        "PhysXPvdSDK",
        "PhysXCooking"
    )

    $destination = Join-Path $ThirdPartyDirectory "PhysX\lib-static\$BuildConfiguration"
    foreach ($libraryName in @(
        "PhysX_static_64.lib",
        "PhysXCommon_static_64.lib",
        "PhysXFoundation_static_64.lib",
        "PhysXExtensions_static_64.lib",
        "PhysXPvdSDK_static_64.lib",
        "PhysXCooking_static_64.lib"
    )) {
        $library = Get-OnlyFile -Root $outputLibraryDirectory -Filter $libraryName
        Copy-Library -Source $library -DestinationDirectory $destination
    }
}

function Ensure-EffekseerSource {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Destination
    )

    Assert-PathUnderRoot -Path $Destination -Root $SourceRoot

    if (!(Test-Path -LiteralPath (Join-Path $Destination "CMakeLists.txt"))) {
        New-Item -ItemType Directory -Force -Path $Destination | Out-Null
        $archive = $EffekseerArchive
        if ([string]::IsNullOrWhiteSpace($archive)) {
            $archive = Join-Path $SourceRoot "EffekseerForCpp$EffekseerVersion.zip"
            Invoke-WebRequest -Uri $EffekseerUrl -OutFile $archive
        }

        $actualHash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($actualHash -ne $EffekseerSha256) {
            throw "Effekseer archive hash mismatch. Expected $EffekseerSha256, actual $actualHash."
        }

        Expand-Archive -LiteralPath $archive -DestinationPath $Destination -Force
    }

    Write-Host "Effekseer source verified: $EffekseerVersion"
}

function Build-Effekseer {
    param(
        [Parameter(Mandatory = $true)]
        [string]$SourceDirectory,

        [Parameter(Mandatory = $true)]
        [string]$BuildConfiguration
    )

    $configurationLower = $BuildConfiguration.ToLowerInvariant()
    $buildDirectory = Join-Path $BuildRoot "effekseer-$configurationLower-static"
    Prepare-BuildDirectory -Directory $buildDirectory

    Invoke-CheckedCommand -Command "cmake" -Arguments @(
        "-S", $SourceDirectory,
        "-B", $buildDirectory,
        "-G", "NMake Makefiles",
        "-DCMAKE_BUILD_TYPE=$BuildConfiguration",
        "-DCMAKE_POLICY_DEFAULT_CMP0091=NEW",
        "-DCMAKE_POLICY_VERSION_MINIMUM=3.5",
        "-DUSE_MSVC_RUNTIME_LIBRARY_DLL=OFF",
        "-DBUILD_EXAMPLES=OFF",
        "-DBUILD_GL=OFF",
        "-DBUILD_DX9=OFF",
        "-DBUILD_DX11=OFF",
        "-DBUILD_DX12=ON",
        "-DBUILD_VULKAN=OFF",
        "-DUSE_XAUDIO2=OFF",
        "-DUSE_DSOUND=OFF",
        "-DUSE_OPENAL=OFF"
    )
    Invoke-CheckedCommand -Command "cmake" -Arguments @("--build", $buildDirectory, "--target", "EffekseerRendererDX12")

    $destination = Join-Path $ThirdPartyDirectory "Effekseer\lib-static\$BuildConfiguration"
    foreach ($libraryName in @(
        "Effekseer.lib",
        "EffekseerRendererCommon.lib",
        "EffekseerRendererLLGI.lib",
        "EffekseerRendererDX12.lib",
        "LLGI.lib"
    )) {
        Copy-Library -Source (Get-OnlyFile -Root $buildDirectory -Filter $libraryName) -DestinationDirectory $destination
    }

    # Effekseer headers include each other by Source Tree relative paths, so copy only headers keeping the same layout.
    $destinationRoot = Join-Path $ThirdPartyDirectory "Effekseer"
    $headerRoot = Join-Path $destinationRoot "include"
    if (Test-Path -LiteralPath $headerRoot) {
        Remove-Item -LiteralPath $headerRoot -Recurse -Force
    }
    foreach ($headerDirectory in @(
        "src\Effekseer",
        "src\EffekseerRendererCommon",
        "src\EffekseerRendererLLGI",
        "src\EffekseerRendererDX12",
        "src\3rdParty\LLGI\src"
    )) {
        $headerSource = Join-Path $SourceDirectory $headerDirectory
        $headerDestination = Join-Path $headerRoot $headerDirectory.Substring(4)
        Get-ChildItem -LiteralPath $headerSource -Recurse -File | Where-Object { $_.Extension -in @(".h", ".inl") } | ForEach-Object {
            $relative = $_.FullName.Substring($headerSource.Length).TrimStart("\")
            $target = Join-Path $headerDestination $relative
            New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
            Copy-Item -LiteralPath $_.FullName -Destination $target -Force
        }
    }
    Copy-Item -LiteralPath (Join-Path $SourceDirectory "LICENSE.txt") -Destination (Join-Path $destinationRoot "LICENSE.txt") -Force
    Write-Host "Effekseer public headers synchronized."
}

function Build-Sdl {
    param(
        [Parameter(Mandatory = $true)]
        [string]$SourceDirectory,

        [Parameter(Mandatory = $true)]
        [string]$BuildConfiguration
    )

    $configurationLower = $BuildConfiguration.ToLowerInvariant()
    $buildDirectory = Join-Path $BuildRoot "sdl3-$configurationLower-static"
    Prepare-BuildDirectory -Directory $buildDirectory

    Invoke-CheckedCommand -Command "cmake" -Arguments @(
        "-S", $SourceDirectory,
        "-B", $buildDirectory,
        "-G", "NMake Makefiles",
        "-DCMAKE_BUILD_TYPE=$BuildConfiguration",
        "-DCMAKE_POLICY_DEFAULT_CMP0091=NEW",
        '-DCMAKE_MSVC_RUNTIME_LIBRARY=MultiThreaded$<$<CONFIG:Debug>:Debug>',
        "-DSDL_SHARED=OFF",
        "-DSDL_STATIC=ON",
        "-DSDL_TEST_LIBRARY=OFF",
        "-DSDL_TESTS=OFF",
        "-DSDL_EXAMPLES=OFF",
        "-DSDL_INSTALL=OFF",
        "-DSDL_AUDIO=OFF",
        "-DSDL_GPU=OFF",
        "-DSDL_RENDER=OFF",
        "-DSDL_CAMERA=OFF"
    )
    Invoke-CheckedCommand -Command "cmake" -Arguments @("--build", $buildDirectory, "--target", "SDL3-static")

    $destination = Join-Path $ThirdPartyDirectory "SDL3\lib-static\$BuildConfiguration"
    Copy-Library -Source (Get-OnlyFile -Root $buildDirectory -Filter "SDL3-static.lib") -DestinationDirectory $destination

    $destinationHeaders = Join-Path $ThirdPartyDirectory "SDL3\include\SDL3"
    New-Item -ItemType Directory -Force -Path $destinationHeaders | Out-Null
    Copy-Item -Path (Join-Path $SourceDirectory "include\SDL3\*") -Destination $destinationHeaders -Force
    Copy-Item -LiteralPath (Join-Path $SourceDirectory "LICENSE.txt") -Destination (Join-Path $ThirdPartyDirectory "SDL3\LICENSE.txt") -Force
    Write-Host "SDL3 public headers synchronized."
}

Import-VisualStudioEnvironment
New-Item -ItemType Directory -Force -Path $SourceRoot, $BuildRoot | Out-Null

$assimpSource = Join-Path $SourceRoot "assimp"
$openAlSource = Join-Path $SourceRoot "openal-soft"
$physXSource = Join-Path $SourceRoot "physx"
$sdlSource = Join-Path $SourceRoot "sdl3"
$effekseerSource = Join-Path $SourceRoot "effekseer"

if ($Libraries -contains "Assimp") {
    Ensure-PinnedRepository -Name "Assimp" -Repository $AssimpRepository -Tag $AssimpTag -Commit $AssimpCommit -Destination $assimpSource
}
if ($Libraries -contains "OpenAL") {
    Ensure-PinnedRepository -Name "OpenAL Soft" -Repository $OpenAlRepository -Tag $OpenAlTag -Commit $OpenAlCommit -Destination $openAlSource
}
if ($Libraries -contains "PhysX") {
    Ensure-PinnedRepository -Name "PhysX" -Repository $PhysXRepository -Tag $PhysXTag -Commit $PhysXCommit -Destination $physXSource
}
if ($Libraries -contains "SDL3") {
    Ensure-PinnedRepository -Name "SDL3" -Repository $SdlRepository -Tag $SdlTag -Commit $SdlCommit -Destination $sdlSource
}

if ($Libraries -contains "Effekseer") {
    Ensure-EffekseerSource -Destination $effekseerSource
}

$configurations = if ($Configuration -eq "All") {
    @("Debug", "Release")
}
else {
    @($Configuration)
}

foreach ($buildConfiguration in $configurations) {
    if ($Libraries -contains "Assimp") {
        Write-Host ""
        Write-Host "=== Assimp $buildConfiguration ==="
        Build-Assimp -SourceDirectory $assimpSource -BuildConfiguration $buildConfiguration
    }
    if ($Libraries -contains "OpenAL") {
        Write-Host ""
        Write-Host "=== OpenAL Soft $buildConfiguration ==="
        Build-OpenAl -SourceDirectory $openAlSource -BuildConfiguration $buildConfiguration
    }
    if ($Libraries -contains "PhysX") {
        Write-Host ""
        Write-Host "=== PhysX $buildConfiguration ==="
        Build-PhysX -RepositoryDirectory $physXSource -BuildConfiguration $buildConfiguration
    }
    if ($Libraries -contains "SDL3") {
        Write-Host ""
        Write-Host "=== SDL3 $buildConfiguration ==="
        Build-Sdl -SourceDirectory $sdlSource -BuildConfiguration $buildConfiguration
    }
    if ($Libraries -contains "Effekseer") {
        Write-Host ""
        Write-Host "=== Effekseer $buildConfiguration ==="
        Build-Effekseer -SourceDirectory $effekseerSource -BuildConfiguration $buildConfiguration
    }
}

Write-Host ""
Write-Host "Static ThirdParty build completed."
Write-Host "Assimp:     $AssimpTag ($AssimpCommit)"
Write-Host "OpenAL Soft: $OpenAlTag ($OpenAlCommit)"
Write-Host "PhysX:       $PhysXTag ($PhysXCommit)"
Write-Host "SDL3:        $SdlTag ($SdlCommit)"
Write-Host "Effekseer:   $EffekseerVersion"
