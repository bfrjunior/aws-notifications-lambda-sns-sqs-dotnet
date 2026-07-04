# 🔔 Notifications System - Lambda + SNS + SQS + DynamoDB

Sistema de notificações serverless usando AWS Lambda, SNS, SQS e DynamoDB com .NET 10.

---

## 🎯 Objetivo

Construir um pipeline serverless event-driven para processamento de notificações, demonstrando o padrão Producer → SNS → SQS → Dispatcher.

---

## 🏗️ Arquitetura

```
Invoke Producer Lambda
    → salva no DynamoDB (Status: Pending)
    → publica no SNS topic
        → SNS fan-out → SQS queue
            → Dispatcher Lambda (trigger SQS)
                → atualiza DynamoDB (Status: Sent)
```

**Serviços AWS:**
- **Lambda** (Producer + Dispatcher) — processamento serverless
- **SNS** — fan-out de eventos
- **SQS** — fila de mensagens com trigger no Lambda
- **DynamoDB** — persistência das notificações

---

## 📁 Estrutura

```
aspire-aws-notifications/
├── src/
│   ├── Notifications.Core/         # Contratos compartilhados
│   │   └── Notification.cs         # NotificationRequest, Notification records
│   ├── Notifications.Producer/     # Lambda Producer
│   │   └── Function.cs             # Recebe request → DynamoDB + SNS
│   ├── Notifications.Dispatcher/   # Lambda Dispatcher
│   │   └── Function.cs             # Consome SQS → atualiza DynamoDB
│   └── AspireAwsNotifications.AppHost/  # AppHost (Aspire)
```

---

## 🚀 Setup AWS

### Recursos necessários

```bash
# DynamoDB
aws dynamodb create-table \
  --table-name Notifications_dev \
  --attribute-definitions AttributeName=NotificationId,AttributeType=S \
  --key-schema AttributeName=NotificationId,KeyType=HASH \
  --billing-mode PAY_PER_REQUEST \
  --region us-east-1

# SNS
aws sns create-topic --name notifications-topic-dev --region us-east-1

# SQS
aws sqs create-queue --queue-name notifications-queue-dev --region us-east-1

# Subscrever SQS no SNS
aws sns subscribe \
  --topic-arn arn:aws:sns:us-east-1:<account-id>:notifications-topic-dev \
  --protocol sqs \
  --notification-endpoint arn:aws:sqs:us-east-1:<account-id>:notifications-queue-dev \
  --region us-east-1
```

### Policy SQS (permite SNS enviar mensagens)

```json
{
  "Version": "2012-10-17",
  "Statement": [{
    "Effect": "Allow",
    "Principal": { "Service": "sns.amazonaws.com" },
    "Action": "sqs:SendMessage",
    "Resource": "arn:aws:sqs:us-east-1:<account-id>:notifications-queue-dev",
    "Condition": {
      "ArnLike": {
        "aws:SourceArn": "arn:aws:sns:us-east-1:<account-id>:notifications-topic-dev"
      }
    }
  }]
}
```

### Variáveis de ambiente dos Lambdas

**Producer:**
- `TABLE_NAME` = `Notifications_dev`
- `TOPIC_ARN` = `<sns-topic-arn>`

**Dispatcher:**
- `TABLE_NAME` = `Notifications_dev`

### Trigger SQS no Dispatcher

**Lambda → notifications-dispatcher → Configuration → Triggers → Add trigger → SQS → notifications-queue-dev**

---

## 🧪 Teste

**Lambda → notifications-producer → Test** com payload:

```json
{
  "UserId": "user-123",
  "Channel": "email",
  "Message": "Welcome! Your account has been created."
}
```

Verifica no DynamoDB → `Notifications_dev` — item deve ter `Status = Sent`.

---

## 🔑 Pontos-Chave

### SNS → SQS (Fan-out)
A fila SQS precisa de uma **policy de acesso** permitindo que o SNS envie mensagens. Sem isso, as mensagens não chegam na fila.

### SQS Event Source Mapping
O trigger SQS no Lambda é um **Event Source Mapping** — AWS poll a fila automaticamente e invoca o Lambda com um batch de mensagens.

### Formato da mensagem
Quando SNS publica para SQS, o body da mensagem SQS é um envelope:
```json
{
  "Message": "<json-original-do-sns>"
}
```
O Dispatcher precisa extrair a propriedade `Message` antes de parsear o payload.

---

## 🛠️ Tecnologias

- **.NET 10** - Runtime dos Lambdas
- **AWSSDK.DynamoDBv2** - Persistência
- **AWSSDK.SimpleNotificationService** - Publicação de eventos
- **Amazon.Lambda.SQSEvents** - Contrato do trigger SQS