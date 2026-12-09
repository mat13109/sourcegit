#!/usr/bin/env bash

set -euo pipefail

arch=
appimage_arch=
case "$RUNTIME" in
    linux-x64)
        arch=amd64
        appimage_arch=x86_64;;
    linux-arm64)
        arch=arm64
        appimage_arch=arm_aarch64;;
    *)
        echo "Unknown runtime $RUNTIME"
        exit 1;;
esac

APPIMAGETOOL_URL=https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-x86_64.AppImage

cd build

if [[ ! -f "appimagetool" ]]; then
    curl --fail -o appimagetool -L "$APPIMAGETOOL_URL"
    chmod +x appimagetool
fi

rm -f SourceGit/{*.dbg,*.pdb}
chmod 755 -R SourceGit

mkdir -p SourceGit.AppDir/opt SourceGit.AppDir/usr/share/{metainfo,applications}

cp -r SourceGit SourceGit.AppDir/opt/sourcegit
desktop-file-install resources/_common/applications/sourcegit.desktop --dir SourceGit.AppDir/usr/share/applications \
    --set-icon com.sourcegit_scm.SourceGit --set-key=Exec --set-value=AppRun
mv SourceGit.AppDir/usr/share/applications/{sourcegit,com.sourcegit_scm.SourceGit}.desktop
cp resources/_common/icons/sourcegit.png SourceGit.AppDir/com.sourcegit_scm.SourceGit.png
ln -rsf SourceGit.AppDir/opt/sourcegit/sourcegit SourceGit.AppDir/AppRun
ln -rsf SourceGit.AppDir/usr/share/applications/com.sourcegit_scm.SourceGit.desktop SourceGit.AppDir
cp resources/appimage/sourcegit.appdata.xml SourceGit.AppDir/usr/share/metainfo/com.sourcegit_scm.SourceGit.appdata.xml

ARCH="$appimage_arch" ./appimagetool -v \
    -u "gh-releases-zsync|mat13109|sourcegit|latest|sourcegit-*.linux.$arch.AppImage.zsync" \
    SourceGit.AppDir "sourcegit-$VERSION.linux.$arch.AppImage"
