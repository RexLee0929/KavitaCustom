#! /bin/bash
# Kavita Custom 一键构建：前端 + 自包含发布包
#
#   bash build-custom.sh            # 默认 linux-x64
#   bash build-custom.sh win-x64
#
# 与上游 build.sh 的区别：
#   - 不清理 node_modules：不存在时才执行 npm ci（本机安全删除钩子会拦截批量删除）
#   - 产物输出到仓库外的 ../_output，仓库内不产生任何构建产物
set -e

cd "$(dirname "$0")"

RID="${1:-linux-x64}"
outputFolder='../_output'
packageFolder="$outputFolder/$RID/Kavita"

ProgressStart() { echo "Start '$1'"; }
ProgressEnd()   { echo "Finish '$1'"; }

ProgressStart 'Building UI'
cd UI/Web
if [ ! -d node_modules ]; then
  echo 'node_modules 缺失，安装前端依赖'
  npm ci --legacy-peer-deps
fi
npm run prod
echo 'Copying built UI to Kavita.Server/wwwroot'
mkdir -p ../../Kavita.Server/wwwroot
cp -R dist/browser/* ../../Kavita.Server/wwwroot
cd ../../
ProgressEnd 'Building UI'

ProgressStart "Publishing $RID"
rm -rf "$outputFolder/$RID"
dotnet publish Kavita.Server/Kavita.Server.csproj \
  -c Release \
  -r "$RID" \
  --self-contained true \
  -o "$packageFolder"
cp -R Kavita.Server/wwwroot/* "$packageFolder"/wwwroot/
rm -rf "$packageFolder"/BuildHost-net472 "$packageFolder"/BuildHost-netcore "$packageFolder"/config/cache-long
cp INSTALL.txt "$packageFolder"/README.txt
cp LICENSE "$packageFolder"/LICENSE.txt
if [ -f "$packageFolder/Kavita.Server.exe" ]; then
  mv "$packageFolder/Kavita.Server.exe" "$packageFolder/Kavita.exe"
else
  mv "$packageFolder/Kavita.Server" "$packageFolder/Kavita"
fi
mkdir -p "$packageFolder"/config
cp Kavita.Server/config/appsettings.json "$packageFolder"/config/appsettings-init.json
ProgressEnd "Publishing $RID"

ProgressStart 'Packaging'
( cd "$outputFolder/$RID" && tar -czf ../kavita-$RID.tar.gz Kavita )
ProgressEnd 'Packaging'

echo "DONE: $(cd "$outputFolder" && pwd)/kavita-$RID.tar.gz"
