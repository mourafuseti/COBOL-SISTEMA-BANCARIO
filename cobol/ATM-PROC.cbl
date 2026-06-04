      *> ATM-PROC: Back-end COBOL completo
      *> Operacoes: 1=Auth 2=Saldo 3=Saque 4=Extrato
      *>            5=Deposito 6=Transferencia 7=TrocarSenha
       IDENTIFICATION DIVISION.
           PROGRAM-ID. ATM-PROC.

       ENVIRONMENT DIVISION.
           INPUT-OUTPUT SECTION.
               FILE-CONTROL.
                   SELECT ARQ-REQ
                       ASSIGN TO "../dados/request.dat"
                       ORGANIZATION IS LINE SEQUENTIAL
                       FILE STATUS IS WS-ST-REQ.
                   SELECT ARQ-RSP
                       ASSIGN TO "../dados/response.dat"
                       ORGANIZATION IS LINE SEQUENTIAL
                       FILE STATUS IS WS-ST-RSP.
                   SELECT ARQ-CONTAS
                       ASSIGN TO "../dados/contas.dat"
                       ORGANIZATION IS LINE SEQUENTIAL
                       FILE STATUS IS WS-ST-CTA.
                   SELECT ARQ-TRANS
                       ASSIGN TO "../dados/transacoes.dat"
                       ORGANIZATION IS LINE SEQUENTIAL
                       FILE STATUS IS WS-ST-TR.
                   SELECT ARQ-AUDIT
                       ASSIGN TO "../dados/auditoria.dat"
                       ORGANIZATION IS LINE SEQUENTIAL
                       FILE STATUS IS WS-ST-AUD.

       DATA DIVISION.
           FILE SECTION.
               FD ARQ-REQ.
               01 FD-REQ.
                   05 REQ-OPER      PIC 9(1).
                   05 REQ-CARTAO    PIC 9(16).
                   05 REQ-SENHA     PIC 9(4).
                   05 REQ-VALOR     PIC 9(7)V99.
                   05 REQ-DESTINO   PIC 9(16).
                   05 REQ-NOVA-SNH  PIC 9(4).

               FD ARQ-RSP.
               01 FD-RSP-LINE       PIC X(350).

               FD ARQ-CONTAS.
               01 FD-CONTA.
                   05 FC-CARTAO     PIC 9(16).
                   05 FC-SENHA      PIC 9(4).
                   05 FC-NOME       PIC X(30).
                   05 FC-SALDO      PIC 9(9)V99.
                   05 FC-LIM-DIA    PIC 9(7)V99.
                   05 FC-TENT       PIC 9(1).
                   05 FC-ATIVA      PIC X(1).

               FD ARQ-TRANS.
               01 FD-TRANS.
                   05 FT-DATA       PIC 9(8).
                   05 FT-HORA       PIC 9(6).
                   05 FT-CARTAO     PIC 9(16).
                   05 FT-TIPO       PIC X(12).
                   05 FT-VALOR      PIC 9(9)V99.
                   05 FT-SALDO-APOS PIC 9(9)V99.

               FD ARQ-AUDIT.
               01 FD-AUDIT-LINE     PIC X(100).

           WORKING-STORAGE SECTION.
               01 WS-ST-REQ    PIC X(2) VALUE SPACES.
               01 WS-ST-RSP    PIC X(2) VALUE SPACES.
               01 WS-ST-CTA    PIC X(2) VALUE SPACES.
               01 WS-ST-TR     PIC X(2) VALUE SPACES.
               01 WS-ST-AUD    PIC X(2) VALUE SPACES.
               01 WS-FIM       PIC X(1) VALUE "N".
               01 WS-I         PIC 9(2) VALUE ZEROS.
               01 WS-J         PIC 9(2) VALUE ZEROS.
               01 WS-TOTAL     PIC 9(2) VALUE ZEROS.
               01 WS-ACHOU     PIC 9(2) VALUE ZEROS.
               01 WS-ACHOU2    PIC 9(2) VALUE ZEROS.

               01 WS-TAB.
                   05 WS-CTA OCCURS 20 TIMES.
                       10 WS-C-CARTAO   PIC 9(16).
                       10 WS-C-SENHA    PIC 9(4).
                       10 WS-C-NOME     PIC X(30).
                       10 WS-C-SALDO    PIC 9(9)V99.
                       10 WS-C-LIM      PIC 9(7)V99.
                       10 WS-C-TENT     PIC 9(1).
                       10 WS-C-ATIVA    PIC X(1).

               01 WS-EXT-TAB.
                   05 WS-EXT OCCURS 5 TIMES.
                       10 WS-EXT-DATA   PIC 9(8).
                       10 WS-EXT-TIPO   PIC X(12).
                       10 WS-EXT-VALOR  PIC 9(9)V99.

               01 WS-EXT-LINHA PIC X(55) VALUE SPACES.

               01 RSP-RETORNO   PIC 9(2)    VALUE ZEROS.
               01 RSP-SALDO     PIC 9(9)V99 VALUE ZEROS.
               01 RSP-NOME      PIC X(30)   VALUE SPACES.
               01 RSP-EXT1      PIC X(55)   VALUE SPACES.
               01 RSP-EXT2      PIC X(55)   VALUE SPACES.
               01 RSP-EXT3      PIC X(55)   VALUE SPACES.
               01 RSP-EXT4      PIC X(55)   VALUE SPACES.
               01 RSP-EXT5      PIC X(55)   VALUE SPACES.
               01 WS-RSP-STR    PIC X(350)  VALUE SPACES.

               01 WS-DH        PIC X(21) VALUE SPACES.
               01 WS-DH-DET REDEFINES WS-DH.
                   05 WS-ANO   PIC 9(4).
                   05 WS-MES   PIC 9(2).
                   05 WS-DIA   PIC 9(2).
                   05 WS-HORA  PIC 9(2).
                   05 WS-MIN   PIC 9(2).
                   05 WS-SEG   PIC 9(2).
                   05 FILLER   PIC X(7).

               01 WS-LIM-EFETIVO  PIC 9(7)V99 VALUE ZEROS.
               01 WS-TIPO-TRANS   PIC X(12)   VALUE SPACES.
               01 WS-AUDIT-STR    PIC X(100)  VALUE SPACES.

       PROCEDURE DIVISION.
           PERFORM LER-REQUEST
           IF WS-ST-REQ NOT = "00"
               MOVE 09 TO RSP-RETORNO
               PERFORM GRAVAR-RSP
               STOP RUN
           END-IF
           PERFORM CARREGAR-CONTAS
           EVALUATE REQ-OPER
               WHEN 1  PERFORM OP-AUTH
               WHEN 2  PERFORM OP-SALDO
               WHEN 3  PERFORM OP-SAQUE
               WHEN 4  PERFORM OP-EXTRATO
               WHEN 5  PERFORM OP-DEPOSITO
               WHEN 6  PERFORM OP-TRANSFERENCIA
               WHEN 7  PERFORM OP-TROCAR-SENHA
               WHEN OTHER MOVE 09 TO RSP-RETORNO
           END-EVALUATE
           PERFORM GRAVAR-AUDIT
           PERFORM GRAVAR-RSP
           STOP RUN.

      *> -------------------------------------------------------
       LER-REQUEST.
           OPEN INPUT ARQ-REQ
           IF WS-ST-REQ NOT = "00" EXIT PARAGRAPH END-IF
           READ ARQ-REQ
           CLOSE ARQ-REQ.

      *> -------------------------------------------------------
       GRAVAR-RSP.
           MOVE SPACES TO WS-RSP-STR
           STRING
               RSP-RETORNO  DELIMITED BY SIZE "|" DELIMITED BY SIZE
               RSP-SALDO    DELIMITED BY SIZE "|" DELIMITED BY SIZE
               RSP-NOME     DELIMITED BY SIZE "|" DELIMITED BY SIZE
               RSP-EXT1     DELIMITED BY SIZE "|" DELIMITED BY SIZE
               RSP-EXT2     DELIMITED BY SIZE "|" DELIMITED BY SIZE
               RSP-EXT3     DELIMITED BY SIZE "|" DELIMITED BY SIZE
               RSP-EXT4     DELIMITED BY SIZE "|" DELIMITED BY SIZE
               RSP-EXT5     DELIMITED BY SIZE
               INTO WS-RSP-STR
           OPEN OUTPUT ARQ-RSP
           WRITE FD-RSP-LINE FROM WS-RSP-STR
           CLOSE ARQ-RSP.

      *> -------------------------------------------------------
       CARREGAR-CONTAS.
           MOVE "N" TO WS-FIM
           MOVE 0   TO WS-TOTAL
           OPEN INPUT ARQ-CONTAS
           IF WS-ST-CTA NOT = "00" EXIT PARAGRAPH END-IF
           READ ARQ-CONTAS AT END MOVE "S" TO WS-FIM END-READ
           PERFORM UNTIL WS-FIM = "S"
               ADD 1 TO WS-TOTAL
               MOVE FC-CARTAO   TO WS-C-CARTAO(WS-TOTAL)
               MOVE FC-SENHA    TO WS-C-SENHA(WS-TOTAL)
               MOVE FC-NOME     TO WS-C-NOME(WS-TOTAL)
               MOVE FC-SALDO    TO WS-C-SALDO(WS-TOTAL)
               MOVE FC-LIM-DIA  TO WS-C-LIM(WS-TOTAL)
               MOVE FC-TENT     TO WS-C-TENT(WS-TOTAL)
               MOVE FC-ATIVA    TO WS-C-ATIVA(WS-TOTAL)
               READ ARQ-CONTAS AT END MOVE "S" TO WS-FIM END-READ
           END-PERFORM
           CLOSE ARQ-CONTAS.

      *> -------------------------------------------------------
       SALVAR-CONTAS.
           OPEN OUTPUT ARQ-CONTAS
           PERFORM VARYING WS-J FROM 1 BY 1 UNTIL WS-J > WS-TOTAL
               MOVE WS-C-CARTAO(WS-J) TO FC-CARTAO
               MOVE WS-C-SENHA(WS-J)  TO FC-SENHA
               MOVE WS-C-NOME(WS-J)   TO FC-NOME
               MOVE WS-C-SALDO(WS-J)  TO FC-SALDO
               MOVE WS-C-LIM(WS-J)    TO FC-LIM-DIA
               MOVE WS-C-TENT(WS-J)   TO FC-TENT
               MOVE WS-C-ATIVA(WS-J)  TO FC-ATIVA
               WRITE FD-CONTA
           END-PERFORM
           CLOSE ARQ-CONTAS.

      *> -------------------------------------------------------
       BUSCAR-CONTA.
           MOVE 0 TO WS-ACHOU
           PERFORM VARYING WS-I FROM 1 BY 1 UNTIL WS-I > WS-TOTAL
               IF WS-C-CARTAO(WS-I) = REQ-CARTAO
                   MOVE WS-I     TO WS-ACHOU
                   MOVE WS-TOTAL TO WS-I
               END-IF
           END-PERFORM.

      *> -------------------------------------------------------
       OP-AUTH.
           PERFORM BUSCAR-CONTA
           MOVE 01 TO RSP-RETORNO
           IF WS-ACHOU = 0 EXIT PARAGRAPH END-IF
           EVALUATE TRUE
               WHEN WS-C-ATIVA(WS-ACHOU) = "B"
                   MOVE 03 TO RSP-RETORNO
               WHEN WS-C-SENHA(WS-ACHOU) NOT = REQ-SENHA
                   ADD 1 TO WS-C-TENT(WS-ACHOU)
                   IF WS-C-TENT(WS-ACHOU) >= 3
                       MOVE "B" TO WS-C-ATIVA(WS-ACHOU)
                       MOVE 03  TO RSP-RETORNO
                   ELSE
                       MOVE 02  TO RSP-RETORNO
                   END-IF
                   PERFORM SALVAR-CONTAS
               WHEN OTHER
                   MOVE 0  TO WS-C-TENT(WS-ACHOU)
                   MOVE 00 TO RSP-RETORNO
                   MOVE WS-C-NOME(WS-ACHOU)  TO RSP-NOME
                   MOVE WS-C-SALDO(WS-ACHOU) TO RSP-SALDO
                   PERFORM SALVAR-CONTAS
           END-EVALUATE
           MOVE "AUTENTICACAO" TO WS-TIPO-TRANS.

      *> -------------------------------------------------------
       OP-SALDO.
           PERFORM BUSCAR-CONTA
           MOVE 01 TO RSP-RETORNO
           IF WS-ACHOU = 0 EXIT PARAGRAPH END-IF
           MOVE 00                    TO RSP-RETORNO
           MOVE WS-C-SALDO(WS-ACHOU) TO RSP-SALDO
           MOVE WS-C-NOME(WS-ACHOU)  TO RSP-NOME
           MOVE "SALDO" TO WS-TIPO-TRANS.

      *> -------------------------------------------------------
       OP-SAQUE.
           PERFORM BUSCAR-CONTA
           MOVE 01 TO RSP-RETORNO
           IF WS-ACHOU = 0 EXIT PARAGRAPH END-IF
      *> Limite noturno: entre 22h e 06h maximo R$500
           MOVE FUNCTION CURRENT-DATE TO WS-DH
           IF WS-HORA >= 22 OR WS-HORA < 6
               MOVE 500.00 TO WS-LIM-EFETIVO
           ELSE
               MOVE WS-C-LIM(WS-ACHOU) TO WS-LIM-EFETIVO
           END-IF
           EVALUATE TRUE
               WHEN REQ-VALOR > WS-C-SALDO(WS-ACHOU)
                   MOVE 04 TO RSP-RETORNO
               WHEN REQ-VALOR > WS-LIM-EFETIVO
                   MOVE 05 TO RSP-RETORNO
               WHEN OTHER
                   SUBTRACT REQ-VALOR FROM WS-C-SALDO(WS-ACHOU)
                   MOVE 00                      TO RSP-RETORNO
                   MOVE WS-C-SALDO(WS-ACHOU)   TO RSP-SALDO
                   MOVE WS-C-NOME(WS-ACHOU)    TO RSP-NOME
                   MOVE "SAQUE"                 TO WS-TIPO-TRANS
                   PERFORM REGISTRAR-TRANS
                   PERFORM SALVAR-CONTAS
           END-EVALUATE.

      *> -------------------------------------------------------
       OP-DEPOSITO.
           PERFORM BUSCAR-CONTA
           MOVE 01 TO RSP-RETORNO
           IF WS-ACHOU = 0 EXIT PARAGRAPH END-IF
           IF REQ-VALOR <= ZEROS
               MOVE 10 TO RSP-RETORNO
               EXIT PARAGRAPH
           END-IF
           ADD REQ-VALOR TO WS-C-SALDO(WS-ACHOU)
           MOVE 00                      TO RSP-RETORNO
           MOVE WS-C-SALDO(WS-ACHOU)   TO RSP-SALDO
           MOVE WS-C-NOME(WS-ACHOU)    TO RSP-NOME
           MOVE "DEPOSITO"              TO WS-TIPO-TRANS
           PERFORM REGISTRAR-TRANS
           PERFORM SALVAR-CONTAS.

      *> -------------------------------------------------------
       OP-TRANSFERENCIA.
      *> Busca conta origem
           PERFORM BUSCAR-CONTA
           MOVE 01 TO RSP-RETORNO
           IF WS-ACHOU = 0 EXIT PARAGRAPH END-IF
      *> Busca conta destino
           MOVE 0 TO WS-ACHOU2
           PERFORM VARYING WS-I FROM 1 BY 1 UNTIL WS-I > WS-TOTAL
               IF WS-C-CARTAO(WS-I) = REQ-DESTINO
                   MOVE WS-I     TO WS-ACHOU2
                   MOVE WS-TOTAL TO WS-I
               END-IF
           END-PERFORM
           IF WS-ACHOU2 = 0
               MOVE 11 TO RSP-RETORNO
               EXIT PARAGRAPH
           END-IF
           IF REQ-VALOR > WS-C-SALDO(WS-ACHOU)
               MOVE 04 TO RSP-RETORNO
               EXIT PARAGRAPH
           END-IF
      *> Debita origem e credita destino
           SUBTRACT REQ-VALOR FROM WS-C-SALDO(WS-ACHOU)
           ADD REQ-VALOR TO WS-C-SALDO(WS-ACHOU2)
           MOVE 00                    TO RSP-RETORNO
           MOVE WS-C-SALDO(WS-ACHOU) TO RSP-SALDO
           MOVE WS-C-NOME(WS-ACHOU)  TO RSP-NOME
           MOVE "TRANSF.ENVIO"        TO WS-TIPO-TRANS
           PERFORM REGISTRAR-TRANS
      *> Registra tambem no destino
           MOVE REQ-CARTAO      TO FT-CARTAO
           MOVE REQ-DESTINO     TO REQ-CARTAO
           MOVE "TRANSF.RECEB"  TO WS-TIPO-TRANS
           MOVE WS-C-SALDO(WS-ACHOU2) TO RSP-SALDO
           PERFORM REGISTRAR-TRANS
           MOVE FT-CARTAO TO REQ-CARTAO
           MOVE WS-C-SALDO(WS-ACHOU) TO RSP-SALDO
           PERFORM SALVAR-CONTAS.

      *> -------------------------------------------------------
       OP-TROCAR-SENHA.
           PERFORM BUSCAR-CONTA
           MOVE 01 TO RSP-RETORNO
           IF WS-ACHOU = 0 EXIT PARAGRAPH END-IF
           MOVE REQ-NOVA-SNH TO WS-C-SENHA(WS-ACHOU)
           MOVE 00 TO RSP-RETORNO
           MOVE WS-C-NOME(WS-ACHOU)  TO RSP-NOME
           MOVE WS-C-SALDO(WS-ACHOU) TO RSP-SALDO
           MOVE "TROCA-SENHA" TO WS-TIPO-TRANS
           PERFORM SALVAR-CONTAS.

      *> -------------------------------------------------------
       OP-EXTRATO.
           MOVE SPACES TO RSP-EXT1 RSP-EXT2 RSP-EXT3
                          RSP-EXT4 RSP-EXT5
           MOVE "N" TO WS-FIM
           PERFORM VARYING WS-I FROM 1 BY 1 UNTIL WS-I > 5
               MOVE ZEROS  TO WS-EXT-DATA(WS-I)
               MOVE SPACES TO WS-EXT-TIPO(WS-I)
               MOVE ZEROS  TO WS-EXT-VALOR(WS-I)
           END-PERFORM
           OPEN INPUT ARQ-TRANS
           IF WS-ST-TR NOT = "00"
               MOVE 00 TO RSP-RETORNO
               EXIT PARAGRAPH
           END-IF
           READ ARQ-TRANS AT END MOVE "S" TO WS-FIM END-READ
           PERFORM UNTIL WS-FIM = "S"
               IF FT-CARTAO = REQ-CARTAO
                   PERFORM SHIFT-EXT
                   MOVE FT-DATA  TO WS-EXT-DATA(1)
                   MOVE FT-TIPO  TO WS-EXT-TIPO(1)
                   MOVE FT-VALOR TO WS-EXT-VALOR(1)
               END-IF
               READ ARQ-TRANS AT END MOVE "S" TO WS-FIM END-READ
           END-PERFORM
           CLOSE ARQ-TRANS
           PERFORM FORMATAR-EXT
           MOVE 00 TO RSP-RETORNO
           PERFORM BUSCAR-CONTA
           IF WS-ACHOU > 0
               MOVE WS-C-SALDO(WS-ACHOU) TO RSP-SALDO
               MOVE WS-C-NOME(WS-ACHOU)  TO RSP-NOME
           END-IF
           MOVE "EXTRATO" TO WS-TIPO-TRANS.

       SHIFT-EXT.
           MOVE WS-EXT-DATA(4)  TO WS-EXT-DATA(5)
           MOVE WS-EXT-TIPO(4)  TO WS-EXT-TIPO(5)
           MOVE WS-EXT-VALOR(4) TO WS-EXT-VALOR(5)
           MOVE WS-EXT-DATA(3)  TO WS-EXT-DATA(4)
           MOVE WS-EXT-TIPO(3)  TO WS-EXT-TIPO(4)
           MOVE WS-EXT-VALOR(3) TO WS-EXT-VALOR(4)
           MOVE WS-EXT-DATA(2)  TO WS-EXT-DATA(3)
           MOVE WS-EXT-TIPO(2)  TO WS-EXT-TIPO(3)
           MOVE WS-EXT-VALOR(2) TO WS-EXT-VALOR(3)
           MOVE WS-EXT-DATA(1)  TO WS-EXT-DATA(2)
           MOVE WS-EXT-TIPO(1)  TO WS-EXT-TIPO(2)
           MOVE WS-EXT-VALOR(1) TO WS-EXT-VALOR(2).

       FORMATAR-EXT.
           PERFORM VARYING WS-I FROM 1 BY 1 UNTIL WS-I > 5
               IF WS-EXT-DATA(WS-I) NOT = ZEROS
                   MOVE SPACES TO WS-EXT-LINHA
                   STRING
                       WS-EXT-DATA(WS-I)(7:2) DELIMITED SIZE
                       "/" WS-EXT-DATA(WS-I)(5:2) DELIMITED SIZE
                       " " WS-EXT-TIPO(WS-I) DELIMITED SPACE
                       " R$" DELIMITED SIZE
                       WS-EXT-VALOR(WS-I) DELIMITED SIZE
                       INTO WS-EXT-LINHA
                   EVALUATE WS-I
                       WHEN 1 MOVE WS-EXT-LINHA TO RSP-EXT1
                       WHEN 2 MOVE WS-EXT-LINHA TO RSP-EXT2
                       WHEN 3 MOVE WS-EXT-LINHA TO RSP-EXT3
                       WHEN 4 MOVE WS-EXT-LINHA TO RSP-EXT4
                       WHEN 5 MOVE WS-EXT-LINHA TO RSP-EXT5
                   END-EVALUATE
               END-IF
           END-PERFORM.

      *> -------------------------------------------------------
       REGISTRAR-TRANS.
           MOVE FUNCTION CURRENT-DATE TO WS-DH
           OPEN EXTEND ARQ-TRANS
           IF WS-ST-TR = "35" OPEN OUTPUT ARQ-TRANS END-IF
           MOVE WS-ANO      TO FT-DATA(1:4)
           MOVE WS-MES      TO FT-DATA(5:2)
           MOVE WS-DIA      TO FT-DATA(7:2)
           MOVE WS-HORA     TO FT-HORA(1:2)
           MOVE WS-MIN      TO FT-HORA(3:2)
           MOVE WS-SEG      TO FT-HORA(5:2)
           MOVE REQ-CARTAO  TO FT-CARTAO
           MOVE WS-TIPO-TRANS TO FT-TIPO
           MOVE REQ-VALOR   TO FT-VALOR
           MOVE RSP-SALDO   TO FT-SALDO-APOS
           WRITE FD-TRANS
           CLOSE ARQ-TRANS.

      *> -------------------------------------------------------
       GRAVAR-AUDIT.
           MOVE FUNCTION CURRENT-DATE TO WS-DH
           MOVE SPACES TO WS-AUDIT-STR
           STRING
               WS-DIA "/" WS-MES "/" WS-ANO " "
                   DELIMITED BY SIZE
               WS-HORA ":" WS-MIN " | "
                   DELIMITED BY SIZE
               REQ-CARTAO " | "
                   DELIMITED BY SIZE
               WS-TIPO-TRANS " | RET="
                   DELIMITED BY SPACE
               RSP-RETORNO
                   DELIMITED BY SIZE
               INTO WS-AUDIT-STR
           OPEN EXTEND ARQ-AUDIT
           IF WS-ST-AUD = "35" OPEN OUTPUT ARQ-AUDIT END-IF
           WRITE FD-AUDIT-LINE FROM WS-AUDIT-STR
           CLOSE ARQ-AUDIT.
