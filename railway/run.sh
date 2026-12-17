#!/bin/sh
# 从 ParaTranz 导出译文生成 gtx/，把有变化的文件上传到 R2，再提交推送到 GitHub。
# 变量：PARATRANZ_TOKEN；GITHUB_TOKEN（只对 CrackTC/Harappa 有 Contents 读写权限的 fine-grained token）；
#       R2_ACCESS_KEY_ID、R2_SECRET_ACCESS_KEY、R2_BUCKET_NAME、R2_ENDPOINT_URL。
set -eu
: "${PARATRANZ_TOKEN:?}" "${GITHUB_TOKEN:?}"
: "${R2_ACCESS_KEY_ID:?}" "${R2_SECRET_ACCESS_KEY:?}" "${R2_BUCKET_NAME:?}" "${R2_ENDPOINT_URL:?}"

repo=/tmp/harappa
rm -rf "$repo"
git clone -q --depth 1 "https://x-access-token:${GITHUB_TOKEN}@github.com/CrackTC/Harappa.git" "$repo"
cd "$repo"

dotnet build/FetchParatranz.cs "$PARATRANZ_TOKEN" gtx

changed=$(git status --porcelain gtx/ | awk '{print $2}')
if [ -z "$changed" ]; then
    echo "No changes detected in GTX files."
    exit 0
fi

export AWS_ACCESS_KEY_ID="$R2_ACCESS_KEY_ID" AWS_SECRET_ACCESS_KEY="$R2_SECRET_ACCESS_KEY" AWS_DEFAULT_REGION=auto
count=0
for file in $changed; do
    if [ -f "$file" ]; then
        aws s3 cp "$file" "s3://$R2_BUCKET_NAME/" --endpoint-url "$R2_ENDPOINT_URL" --only-show-errors
        count=$((count + 1))
    fi
done
echo "Uploaded $count changed files to R2"

git add gtx/
git -c user.name="harappa-export" -c user.email="harappa-export@railway.invalid" \
    commit -q -m "Update GTX files from Paratranz"
git push -q origin HEAD:main
echo "Pushed $(git rev-parse --short HEAD)"
