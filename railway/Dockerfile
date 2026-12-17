# harappa-export：Railway 上每小时运行一次的定时任务，做的事见 run.sh。
# 代码在运行时从 GitHub clone，改 build/FetchParatranz.cs 不用重新部署；只有这个目录变了才需要重新构建镜像。
FROM mcr.microsoft.com/dotnet/sdk:10.0

# 上传 R2 用的 AWS CLI（和原来的 GitHub 工作流一样）
RUN apt-get update \
 && apt-get install -y --no-install-recommends unzip \
 && rm -rf /var/lib/apt/lists/* \
 && curl -fsSL https://awscli.amazonaws.com/awscli-exe-linux-x86_64.zip -o /tmp/awscli.zip \
 && unzip -q /tmp/awscli.zip -d /tmp \
 && /tmp/aws/install \
 && rm -rf /tmp/aws /tmp/awscli.zip

COPY railway/run.sh /opt/harappa/run.sh

# Railway 不会结束卡住的运行，而上一次没结束时会跳过之后的每一次：超过 30 分钟就自己退出
CMD ["timeout", "30m", "sh", "/opt/harappa/run.sh"]
